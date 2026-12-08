using UnityEngine;

public class SledController : MonoBehaviour
{
    [Header("Intro")]
    public float startHeight = 50f;

    [Header("Movement")]
    public float forwardSpeed = 15f;
    public float lateralSpeed = 14f;
    public Vector2 moveRange = new Vector2(10f, 6f);  // Max X/Y distance from the rail

    [Header("Collision")]
    public Vector3 hitboxSize = new Vector3(1.5f, 0.8f, 2f);
    public int obstacleDamage = 10;
    public bool ignoreTerrain = true;      // Terrain colliders don't block
    public float groundTolerance = 0.3f;   // Colliders whose top is below the sled's bottom count as ground

    [Header("Visual tilt (degrees)")]
    public float maxYawAngle = 25f;
    public float maxPitchAngle = 20f;
    public float maxRollAngle = 45f;

    [Header("Smoothing")]
    public float smoothing = 5f;

    // Read by the camera
    public Vector2 Offset { get; private set; }
    public Vector2 SmoothInput { get; private set; }

    Vector3 rail;
    PlayerHealth health;
    readonly Collider[] buffer = new Collider[32];

    void Start()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        health = GetComponent<PlayerHealth>();
        rail = transform.position;
        rail.y += startHeight;
    }

    void Update()
    {
        Vector2 input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        SmoothInput = Vector2.Lerp(SmoothInput, input, smoothing * Time.deltaTime);

        rail.z += forwardSpeed * Time.deltaTime;

        // Try each axis separately so you slide along walls instead of sticking
        Vector2 move = SmoothInput * lateralSpeed * Time.deltaTime;
        Vector2 offset = Offset;

        float newX = Mathf.Clamp(offset.x + move.x, -moveRange.x, moveRange.x);
        if (!Blocked(rail + new Vector3(newX, offset.y, 0f))) offset.x = newX;

        float newY = Mathf.Clamp(offset.y + move.y, -moveRange.y, moveRange.y);
        if (!Blocked(rail + new Vector3(offset.x, newY, 0f))) offset.y = newY;

        Offset = offset;
        transform.position = rail + new Vector3(offset.x, offset.y, 0f);

        // The rail keeps moving: if an obstacle ends up on top of us, take damage
        if (Blocked(transform.position) && health != null)
            health.TakeDamage(obstacleDamage);

        transform.rotation = Quaternion.Euler(
            -SmoothInput.y * maxPitchAngle,
             SmoothInput.x * maxYawAngle,
            -SmoothInput.x * maxRollAngle);
    }

    bool Blocked(Vector3 position)
    {
        int count = Physics.OverlapBoxNonAlloc(
            position, hitboxSize * 0.5f, buffer, Quaternion.identity,
            ~0, QueryTriggerInteraction.Ignore);

        float bottom = position.y - hitboxSize.y * 0.5f;

        for (int i = 0; i < count; i++)
        {
            Collider c = buffer[i];

            if (c.transform.IsChildOf(transform)) continue;        // Our own colliders
            if (ignoreTerrain && c is TerrainCollider) continue;   // Terrain
            if (c.bounds.max.y <= bottom + groundTolerance) continue; // Flat ground

            Debug.Log("Bloqueado por " + c.name);
            return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, hitboxSize);
    }

    public void Teleport(Vector3 targetPosition)
    {
        rail = targetPosition;
        Offset = Vector2.zero;
        SmoothInput = Vector2.zero;
        transform.position = rail;
        transform.rotation = Quaternion.identity;
    }
}