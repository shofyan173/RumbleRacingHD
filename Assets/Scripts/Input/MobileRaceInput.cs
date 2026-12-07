using UnityEngine;

public class MobileRaceInput : MonoBehaviour
{
    [SerializeField] private ArcadeCarController car;
    private float throttle;
    private float steering;
    private bool drift;
    private bool nitro;

    public void SetThrottle(float value) => throttle = Mathf.Clamp(value, -1f, 1f);
    public void SetSteering(float value) => steering = Mathf.Clamp(value, -1f, 1f);
    public void SetDrift(bool value) => drift = value;
    public void SetNitro(bool value) => nitro = value;

    private void Update()
    {
        if (car != null) car.SetInput(throttle, steering, drift, nitro);
    }
}
