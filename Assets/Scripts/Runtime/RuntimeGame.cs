using System;
using System.Collections.Generic;
using UnityEngine;

public static class RuntimeGame
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartGame()
    {
        if (Object.FindObjectOfType<RumbleRuntime>() == null)
            new GameObject("Rumble Racing Runtime").AddComponent<RumbleRuntime>();
    }
}

public class RumbleRuntime : MonoBehaviour
{
    Material asphalt, neon, playerPaint, rivalPaint, buildingMat, pickupMat;
    ArcadeVehicle player;
    Camera cam;
    readonly List<Vector3> route = new List<Vector3>();
    readonly List<ArcadeVehicle> rivals = new List<ArcadeVehicle>();
    int weapon = 0;
    bool setupError;
    string[] weaponNames = { "ROCKET", "MINE", "EMP" };
    float raceTime;
    int lap = 1;
    const float radiusX = 58f, radiusZ = 34f;

    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        BuildCamera(); // Create a visible camera before any runtime setup can fail.
        try
        {
            MakeMaterials();
            BuildWorld();
            BuildRoute();
            BuildCars();
        }
        catch (Exception ex)
        {
            Debug.LogError("[RumbleRacingHD] Runtime scene setup failed: " + ex);
            setupError = true;
        }
        if (cam != null)
        {
            cam.enabled = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.025f, 0.06f, 1f);
        }
    }

    void MakeMaterials()
    {
        asphalt = Mat(new Color(.055f,.065f,.085f));
        neon = Mat(new Color(.0f,.85f,1f), .35f);
        playerPaint = Mat(new Color(.95f,.12f,.045f), .25f);
        rivalPaint = Mat(new Color(.12f,.38f,.95f), .2f);
        buildingMat = Mat(new Color(.045f,.055f,.09f));
        pickupMat = Mat(new Color(1f,.65f,.05f), .25f);
    }
    Material Mat(Color c, float metallic = 0f)
    {
        // Android may strip shaders referenced only through Shader.Find.
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null)
        {
            Debug.LogError("[RumbleRacingHD] No compatible material shader was found.");
            return null;
        }
        var material = new Material(shader);
        material.color = c;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        return material;
    }
    GameObject Cube(string n, Vector3 p, Vector3 s, Material m, Transform parent=null)
    { var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.SetParent(parent); g.transform.position=p; g.transform.localScale=s; if(m)g.GetComponent<Renderer>().material=m; return g; }
    void BuildWorld()
    {
        RenderSettings.ambientLight = new Color(.24f,.27f,.38f);
        var light=new GameObject("Moonlight").AddComponent<Light>(); light.type=LightType.Directional; light.intensity=1.1f; light.transform.rotation=Quaternion.Euler(48,-32,0);
        Cube("City ground",Vector3.down*1.2f,new Vector3(240,1,180),Mat(new Color(.025f,.035f,.05f)));
        // Oval asphalt circuit made from connected road slabs.
        for(int i=0;i<64;i++)
        {
            float a=i*Mathf.PI*2/64f, b=(i+1)*Mathf.PI*2/64f;
            Vector3 p=new Vector3(Mathf.Cos(a)*radiusX,0,Mathf.Sin(a)*radiusZ);
            Vector3 q=new Vector3(Mathf.Cos(b)*radiusX,0,Mathf.Sin(b)*radiusZ);
            Vector3 d=q-p; var road=Cube("Circuit road", (p+q)*.5f,new Vector3(15f,.35f,d.magnitude+1.4f),asphalt);
            road.transform.rotation=Quaternion.LookRotation(d.normalized,Vector3.up);
            var stripe=Cube("Neon edge", (p+q)*.5f+Vector3.up*.19f,new Vector3(.22f,.08f,d.magnitude),neon);
            stripe.transform.rotation=road.transform.rotation;
        }
        // Downtown skyline and street lights.
        for(int i=0;i<34;i++)
        {
            float a=i* Mathf.PI*2/34f;
            Vector3 p=new Vector3(Mathf.Cos(a)*Random.Range(78f,103f),0,Mathf.Sin(a)*Random.Range(51f,72f));
            float h=Random.Range(12f,32f);
            Cube("Neon city tower",p+Vector3.up*h*.5f,new Vector3(Random.Range(7f,12f),h,Random.Range(7f,12f)),buildingMat);
            Cube("Tower sign",p+Vector3.up*(h*.55f),new Vector3(4f,.35f,.35f),neon);
        }
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI*2/12f; Vector3 p=new Vector3(Mathf.Cos(a)*radiusX,0,Mathf.Sin(a)*radiusZ);
            Cube("Track barrier",p+Vector3.up*.8f,new Vector3(2f,1.6f,5f),pickupMat);
        }
        // Jump ramps on two straights.
        var ramp=Cube("Stunt jump ramp",new Vector3(0,.65f,34),new Vector3(12,1.3f,9),pickupMat); ramp.transform.rotation=Quaternion.Euler(-12,0,0);
        var ramp2=Cube("Stunt jump ramp",new Vector3(0,.65f,-34),new Vector3(12,1.3f,9),pickupMat); ramp2.transform.rotation=Quaternion.Euler(12,180,0);
    }
    void BuildRoute()
    {
        for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64f; route.Add(new Vector3(Mathf.Cos(a)*radiusX,.6f,Mathf.Sin(a)*radiusZ));}
    }
    void BuildCars()
    {
        player=MakeCar("PLAYER",new Vector3(0,.8f,-radiusZ),playerPaint,true); player.transform.rotation=Quaternion.Euler(0,90,0);
        for(int i=0;i<4;i++){var r=MakeCar("RIVAL "+(i+1),route[(i*12+8)%route.Count]+Vector3.up*.8f,rivalPaint,false);r.SetRoute(route,(i*12+8)%route.Count);rivals.Add(r);}
    }
    ArcadeVehicle MakeCar(string n,Vector3 p,Material paint,bool isPlayer)
    {
        var root=new GameObject(n); root.transform.position=p;
        var body=Cube("Tuner body",new Vector3(0,.55f,0),new Vector3(2.1f,.65f,4.1f),paint,root.transform); body.transform.localPosition=new Vector3(0,.55f,0);
        var cabin=Cube("Cabin",new Vector3(0,1.08f,-.25f),new Vector3(1.55f,.58f,1.9f),Mat(new Color(.025f,.04f,.07f)),root.transform); cabin.transform.localPosition=new Vector3(0,1.08f,-.25f);
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){var w=GameObject.CreatePrimitive(PrimitiveType.Cylinder);w.name="Wheel";w.transform.SetParent(root.transform);w.transform.localPosition=new Vector3(x*1.05f,.25f,z*1.35f);w.transform.localScale=new Vector3(.48f,.22f,.48f);w.transform.localRotation=Quaternion.Euler(0,0,90);w.GetComponent<Renderer>().material=Mat(Color.black);}
        var rb=root.AddComponent<Rigidbody>();rb.mass=1150;rb.drag=.12f;rb.angularDrag=2.5f;rb.centerOfMass=new Vector3(0,-.35f,0);rb.interpolation=RigidbodyInterpolation.Interpolate;rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        var v=root.AddComponent<ArcadeVehicle>();v.Init(isPlayer,rb);return v;
    }
    void BuildCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cam = cameraObject.AddComponent<Camera>();
        }
        cam.enabled = true;
        cam.fieldOfView = 68f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.015f, 0.025f, 0.06f, 1f);
        cam.cullingMask = -1;
        cam.transform.position = new Vector3(0f, 12f, -52f);
        cam.transform.LookAt(Vector3.zero);
        if (cam.GetComponent<AudioListener>() == null)
            cam.gameObject.AddComponent<AudioListener>();
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (player == null)
        {
            cam.transform.LookAt(Vector3.zero);
            return;
        }
        Vector3 target = player.transform.position - player.transform.forward * 10f + Vector3.up * 5.5f;
        cam.transform.position = Vector3.Lerp(cam.transform.position, target, Time.deltaTime * 5f);
        Vector3 lookPoint = player.transform.position + player.transform.forward * 5f + Vector3.up * 1.2f;
        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation,
            Quaternion.LookRotation(lookPoint - cam.transform.position, Vector3.up), Time.deltaTime * 6f);
    }
    void Update(){raceTime+=Time.deltaTime; if(player)player.Drive(Input.GetAxis("Vertical"),Input.GetAxis("Horizontal"),Input.GetKey(KeyCode.Space),Input.GetKey(KeyCode.LeftShift));}
    void OnGUI()
    {
        float w=Screen.width,h=Screen.height; GUI.skin.button.fontSize=Mathf.RoundToInt(h*.045f);GUI.skin.label.fontSize=Mathf.RoundToInt(h*.045f);
        GUI.color=new Color(.02f,.04f,.08f,.82f);GUI.Box(new Rect(12,12,250,92),"");GUI.color=Color.white;
        GUI.Label(new Rect(25,18,230,34),"RUMBLE RACING HD");
        GUI.Label(new Rect(25,55,230,35),Mathf.RoundToInt(player?player.Speed*3.6f:0)+" KM/H");
        if (setupError)
        {
            GUI.color = Color.yellow;
            GUI.Label(new Rect(w * 0.25f, h * 0.42f, w * 0.5f, 60f), "SCENE SETUP ERROR - CHECK PLAYER LOG");
            GUI.color = Color.white;
        }
        GUI.color=Color.cyan;GUI.Label(new Rect(w*.42f,15,w*.25f,36),"NIGHT CITY • LAP "+lap);GUI.color=Color.white;
        float bw=w*.13f,bh=h*.19f;
        bool left=GUI.RepeatButton(new Rect(20,h-bh-20,bw,bh),"◀");
        bool right=GUI.RepeatButton(new Rect(30+bw,h-bh-20,bw,bh),"▶");
        bool gas=GUI.RepeatButton(new Rect(w-bw-20,h-bh-20,bw,bh),"GAS");
        bool brake=GUI.RepeatButton(new Rect(w-2*bw-35,h-bh-20,bw,bh),"BRAKE");
        bool drift=GUI.RepeatButton(new Rect(w-2*bw-35,h-2*bh-30,bw,bh*.72f),"DRIFT");
        if(player)player.Drive(gas?1:brake?-1:0,(right?1:0)-(left?1:0),drift,false);
        if(GUI.Button(new Rect(w-bw-20,20,bw,55),"FIRE\\n"+weaponNames[weapon])){FireWeapon();weapon=(weapon+1)%weaponNames.Length;}
        if(GUI.Button(new Rect(w-2*bw-35,20,bw,55),"NITRO"))player.Boost();
        GUI.color=Color.yellow;GUI.Label(new Rect(w*.43f,h-48,250,35),"DRIFT • NITRO • COMBAT");GUI.color=Color.white;
    }
    void FireWeapon()
    {
        if(!player)return;
        if(weapon==0){var orb=GameObject.CreatePrimitive(PrimitiveType.Sphere);orb.name="Rocket";orb.transform.position=player.transform.position+player.transform.forward*3+Vector3.up;orb.transform.localScale=Vector3.one*.65f;orb.GetComponent<Renderer>().material=pickupMat;var rb=orb.AddComponent<Rigidbody>();rb.useGravity=false;rb.velocity=player.transform.forward*32;Destroy(orb,2.5f);}
        else if(weapon==1){var mine=GameObject.CreatePrimitive(PrimitiveType.Sphere);mine.name="Track mine";mine.transform.position=player.transform.position-player.transform.forward*3;mine.transform.localScale=Vector3.one*.9f;mine.GetComponent<Renderer>().material=pickupMat;Destroy(mine,12);}
        else {foreach(var r in rivals)r.Stun(2.5f);}
    }
}

public class ArcadeVehicle : MonoBehaviour
{
    Rigidbody rb; bool human; float throttle,steer; bool drifting; float nitro=4f,stun; List<Vector3> path; int target;
    public float Speed=>rb?rb.velocity.magnitude:0;
    public void Init(bool player,Rigidbody body){human=player;rb=body;}
    public void SetRoute(List<Vector3> p,int start){path=p;target=start;}
    public void Drive(float t,float s,bool d,bool boost){throttle=Mathf.Clamp(t,-1,1);steer=Mathf.Clamp(s,-1,1);drifting=d;if(boost)Boost();}
    public void Boost(){if(nitro>0){rb.AddForce(transform.forward*18000f);nitro=Mathf.Max(0,nitro-1f);}}
    public void Stun(float seconds){stun=seconds;}
    void FixedUpdate()
    {
        if(!rb)return;
        if(!human&&path!=null&&path.Count>0){if(stun>0)stun-=Time.fixedDeltaTime;else{Vector3 delta=path[target]-transform.position;if(delta.magnitude<9)target=(target+1)%path.Count;Vector3 local=transform.InverseTransformPoint(path[target]);steer=Mathf.Clamp(local.x/8f,-1,1);throttle=1f;drifting=Mathf.Abs(steer)>.55f;}}
        if(stun>0){rb.velocity*=.96f;return;}
        Vector3 localV=transform.InverseTransformDirection(rb.velocity);
        rb.AddForce(transform.forward*throttle*(throttle>=0?10500f:6500f));
        float speed=Mathf.Clamp01(rb.velocity.magnitude/8f);
        if(rb.velocity.sqrMagnitude>.5f)rb.MoveRotation(rb.rotation*Quaternion.Euler(0,steer*105f*Mathf.Lerp(.25f,1f,speed)*Time.fixedDeltaTime,0));
        localV.x=Mathf.Lerp(localV.x,0,(drifting?1.1f:5.5f)*Time.fixedDeltaTime);
        rb.velocity=transform.TransformDirection(localV);
        if(rb.velocity.magnitude>34)rb.velocity=rb.velocity.normalized*34;
    }
}
