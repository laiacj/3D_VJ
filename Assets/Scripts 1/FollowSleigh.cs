using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    [SerializeField] private SledController sled;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -6f); // Closer = smaller Z
    [SerializeField] private float followAmount = 0.3f;   // How much X/Y of the sled the camera follows (0 = fixed)
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Camera tilt (degrees)")]
    [SerializeField] private float yaw = 4f;
    [SerializeField] private float pitch = 3f;
    [SerializeField] private float roll = 5f;
    [SerializeField] private float rotationSmoothing = 6f;

    Vector2 velocity;
    Vector2 currentXY;
    bool initialized;

    void LateUpdate()
    {
        if (sled == null) return;

        Vector2 o = sled.Offset;
        Vector3 rail = sled.transform.position - new Vector3(o.x, o.y, 0f);

        Vector2 targetXY = new Vector2(
            rail.x + offset.x + o.x * followAmount,
            rail.y + offset.y + o.y * followAmount);

        if (!initialized) { currentXY = targetXY; initialized = true; }

        // Smooth only X/Y; Z follows exactly so the distance never changes
        currentXY = Vector2.SmoothDamp(currentXY, targetXY, ref velocity, smoothTime);
        transform.position = new Vector3(currentXY.x, currentXY.y, rail.z + offset.z);

        // Slight tilt with the sled to give a sense of motion
        Vector2 input = sled.SmoothInput;
        Quaternion targetRot = Quaternion.Euler(-input.y * pitch, input.x * yaw, -input.x * roll);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSmoothing * Time.deltaTime);
    }
}