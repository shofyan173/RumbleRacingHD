using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ArcadeCarController : MonoBehaviour
{
    [Header("Driving")]
    [SerializeField] private float acceleration = 24f;
    [SerializeField] private float reverseAcceleration = 12f;
    [SerializeField] private float maxSpeed = 32f;
    [SerializeField] private float steering = 95f;
    [SerializeField] private float grip = 7f;

    [Header("Boost")]
    [SerializeField] private float nitroAcceleration = 34f;
    [SerializeField] private float nitroCapacity = 3f;
    [SerializeField] private float nitroRecharge = 0.18f;

    private Rigidbody body;
    private float throttle;
    private float steer;
    private bool drifting;
    private bool boosting;
    private float nitro;

    public float SpeedKph => body == null ? 0f : body.velocity.magnitude * 3.6f;
    public float Nitro01 => nitroCapacity <= 0f ? 0f : nitro / nitroCapacity;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = new Vector3(0f, -0.45f, 0f);
        body.interpolation = RigidbodyInterpolation.Interpolate;
        nitro = nitroCapacity;
    }

    public void SetInput(float drive, float turn, bool isDrifting, bool useBoost)
    {
        throttle = Mathf.Clamp(drive, -1f, 1f);
        steer = Mathf.Clamp(turn, -1f, 1f);
        drifting = isDrifting;
        boosting = useBoost;
    }

    private void FixedUpdate()
    {
        if (body == null) return;

        Vector3 localVelocity = transform.InverseTransformDirection(body.velocity);
        float driveForce = throttle >= 0f ? acceleration : reverseAcceleration;

        if (throttle > 0f && boosting && nitro > 0f)
        {
            body.AddForce(transform.forward * nitroAcceleration, ForceMode.Acceleration);
            nitro = Mathf.Max(0f, nitro - Time.fixedDeltaTime);
        }
        else
        {
            nitro = Mathf.Min(nitroCapacity, nitro + nitroRecharge * Time.fixedDeltaTime);
        }

        body.AddForce(transform.forward * throttle * driveForce, ForceMode.Acceleration);

        float speedFactor = Mathf.Clamp01(body.velocity.magnitude / 4f);
        float turnFactor = Mathf.Lerp(0.35f, 1f, speedFactor);
        float driftFactor = drifting ? 1.35f : 1f;
        if (body.velocity.sqrMagnitude > 0.5f)
            body.MoveRotation(body.rotation * Quaternion.Euler(0f, steer * steering * turnFactor * driftFactor * Time.fixedDeltaTime, 0f));

        float lateralGrip = drifting ? grip * 0.28f : grip;
        localVelocity.x = Mathf.Lerp(localVelocity.x, 0f, lateralGrip * Time.fixedDeltaTime);
        Vector3 correctedVelocity = transform.TransformDirection(localVelocity);

        float forwardSpeed = Vector3.Dot(correctedVelocity, transform.forward);
        if (forwardSpeed > maxSpeed)
            correctedVelocity -= transform.forward * (forwardSpeed - maxSpeed);

        body.velocity = correctedVelocity;
    }
}
