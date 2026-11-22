using UnityEngine;

public class SledController : MonoBehaviour
{
    [Header("Movement")]
    public float forwardSpeed = 15f;

    [Header("Turning (max degrees)")]
    public float maxYawAngle = 40f;      // Nose left/right
    public float maxPitchAngle = 30f;    // Nose up/down
    public float maxRollAngle = 45f;     // Sideways tilt (visual only)

    [Header("Smoothing")]
    public float smoothing = 3f;         // Higher = more responsive

    Rigidbody rb;
    float inputX, inputY;
    float yaw, pitch, roll;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        // GetAxis (not Raw) already adds a little smoothing on press/release
        inputX = Input.GetAxis("Horizontal");
        inputY = Input.GetAxis("Vertical");
    }

    void FixedUpdate()
    {
        float targetYaw = inputX * maxYawAngle;
        float targetPitch = inputY * maxPitchAngle * -1f;
        float targetRoll = -inputX * maxRollAngle;

        float t = smoothing * Time.fixedDeltaTime;
        yaw = Mathf.Lerp(yaw, targetYaw, t);
        pitch = Mathf.Lerp(pitch, targetPitch, t);
        roll = Mathf.Lerp(roll, targetRoll, t);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, roll);
        rb.MoveRotation(rotation);

        rb.velocity = rotation * Vector3.forward * forwardSpeed;
        rb.angularVelocity = Vector3.zero;
    }
}