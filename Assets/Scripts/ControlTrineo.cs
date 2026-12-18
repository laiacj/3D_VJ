using UnityEngine;

public class SledController : MonoBehaviour
{
    [Header("Movement")]
    public float forwardSpeed = 15f;
    public float lateralSpeed = 14f;
    public Vector2 moveRange = new Vector2(10f, 6f);

    [Header("Intro")]
    public float startHeight = 30f;

    [Header("Collision")]
    public Vector3 hitboxSize = new Vector3(1.5f, 0.8f, 2f);
    public int obstacleDamage = 10;
    public bool ignoreTerrain = true;
    public float groundTolerance = 0.3f;

    [Header("Visual tilt (degrees)")]
    public float maxYawAngle = 25f;
    public float maxPitchAngle = 20f;
    public float maxRollAngle = 45f;

    [Header("Smoothing")]
    public float smoothing = 5f;

    [Header("Barrel roll (Space)")]
    public KeyCode rollKey = KeyCode.Space;
    public float rollDuration = 0.7f;      // Seconds for the full 360
    public float rollCooldown = 1.5f;      // Counted from the end of the roll
    public float shieldExtraTime = 0.3f;   // Shield lasts a bit longer than the roll
    public float rollDashBoost = 1.6f;     // Lateral speed multiplier during the roll
    public float shieldRadius = 2.5f;
    public Color shieldColor = new Color(0.3f, 0.8f, 1f, 0.3f);

    [Header("Stop")]
    public float stopAfterSeconds = 60f;   // Time until it starts braking (0 = never stops)
    public float brakeDuration = 5f;       // Seconds to go from full speed to 0
    public float brakeDescent = 4f;

    public bool HasStopped { get; private set; }
    public float CurrentSpeed => currentSpeed;

    float currentSpeed;
    float elapsed;
    float startZ;
    float descentApplied;

    // Read by the camera
    public Vector2 Offset { get; private set; }
    public Vector2 SmoothInput { get; private set; }
    public float RollCooldown01 =>
    rollTimer >= 0f ? 1f : Mathf.Clamp01((nextRollTime - Time.time) / rollCooldown);

    Vector3 rail;
    PlayerHealth health;
    readonly Collider[] buffer = new Collider[32];

    float rollTimer = -1f;     // -1 = not rolling
    float rollDir = 1f;
    float nextRollTime;
    float shieldTimer;
    GameObject shield;
    Material shieldMat;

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
        startZ = rail.z;
        CreateShield();
        currentSpeed = forwardSpeed;
    }

    void Update()
    {
        Vector2 input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        SmoothInput = Vector2.Lerp(SmoothInput, input, smoothing * Time.deltaTime);

        HandleBarrelRoll(input);

        elapsed += Time.deltaTime;

        if (stopAfterSeconds > 0f && elapsed >= stopAfterSeconds)
        {
            // Linear braking down to 0
            float decel = brakeDuration > 0f ? forwardSpeed / brakeDuration : forwardSpeed * 1000f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, decel * Time.deltaTime);
            float progress = forwardSpeed > 0f ? 1f - currentSpeed / forwardSpeed : 1f;
            progress = Mathf.SmoothStep(0f, 1f, progress);      // Soft start and end
            float targetDescent = brakeDescent * progress;
            rail.y -= targetDescent - descentApplied;
            descentApplied = targetDescent;
            if (currentSpeed <= 0f) HasStopped = true;
        }
        else
        {
            currentSpeed = forwardSpeed;
        }

        rail.z += currentSpeed * Time.deltaTime;

        float speed = lateralSpeed * (rollTimer >= 0f ? rollDashBoost : 1f);
        Vector2 move = SmoothInput * speed * Time.deltaTime;
        Vector2 offset = Offset;

        float newX = Mathf.Clamp(offset.x + move.x, -moveRange.x, moveRange.x);
        if (!Blocked(rail + new Vector3(newX, offset.y, 0f))) offset.x = newX;

        float newY = Mathf.Clamp(offset.y + move.y, -moveRange.y, moveRange.y);
        if (!Blocked(rail + new Vector3(offset.x, newY, 0f))) offset.y = newY;
        Offset = offset;
        transform.position = rail + new Vector3(offset.x, offset.y, 0f);

        // Obstacle damage (ignored automatically while the shield is on)
        if (Blocked(transform.position) && health != null)
            health.TakeDamage(obstacleDamage);

        // Base tilt + extra 360 spin around the sled's own forward axis
        Quaternion baseRot = Quaternion.Euler(
            -SmoothInput.y * maxPitchAngle,
             SmoothInput.x * maxYawAngle,
            -SmoothInput.x * maxRollAngle);

        float spin = 0f;
        if (rollTimer >= 0f)
        {
            float t = Mathf.Clamp01(rollTimer / rollDuration);
            spin = -rollDir * 360f * Mathf.SmoothStep(0f, 1f, t);
        }
        transform.rotation = baseRot * Quaternion.AngleAxis(spin, Vector3.forward);
    }

    // ---------- Barrel roll + shield ----------

    void HandleBarrelRoll(Vector2 input)
    {
        if (rollTimer < 0f && Input.GetKeyDown(rollKey) && Time.time >= nextRollTime)
        {
            rollTimer = 0f;
            // Roll toward the side you're steering; right by default
            rollDir = Mathf.Abs(input.x) > 0.1f ? Mathf.Sign(input.x) : 1f;
            shieldTimer = rollDuration + shieldExtraTime;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayBarrelRoll();
        }

        if (rollTimer >= 0f)
        {
            rollTimer += Time.deltaTime;
            if (rollTimer >= rollDuration)
            {
                rollTimer = -1f;
                nextRollTime = Time.time + rollCooldown;
            }
        }

        bool shieldOn = shieldTimer > 0f;
        if (shieldOn) shieldTimer -= Time.deltaTime;

        if (health != null) health.invulnerable = shieldOn;

        if (shield != null)
        {
            shield.SetActive(shieldOn);
            if (shieldOn)
            {
                // Soft pulse and a fade-out at the end
                float pulse = 1f + Mathf.Sin(Time.time * 20f) * 0.05f;
                shield.transform.localScale = Vector3.one * shieldRadius * 2f * pulse;

                Color c = shieldColor;
                c.a *= Mathf.Clamp01(shieldTimer / 0.2f);
                shieldMat.color = c;
            }
        }
    }

    void CreateShield()
    {
        shield = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shield.name = "Shield";
        Destroy(shield.GetComponent<Collider>());   // Visual only, must not block anything

        shield.transform.SetParent(transform, false);
        shield.transform.localPosition = Vector3.zero;

        shieldMat = new Material(Shader.Find("Sprites/Default"));
        shieldMat.color = shieldColor;
        Renderer r = shield.GetComponent<Renderer>();
        r.material = shieldMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        shield.SetActive(false);
    }

    // ---------- Collision ----------

    bool Blocked(Vector3 position)
    {
        int count = Physics.OverlapBoxNonAlloc(
            position, hitboxSize * 0.5f, buffer, Quaternion.identity,
            ~0, QueryTriggerInteraction.Ignore);

        float bottom = position.y - hitboxSize.y * 0.5f;

        for (int i = 0; i < count; i++)
        {
            Collider c = buffer[i];

            if (c.transform.IsChildOf(transform)) continue;
            if (ignoreTerrain && c is TerrainCollider) continue;
            if (c.bounds.max.y <= bottom + groundTolerance) continue;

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
        descentApplied = 0f;
        Offset = Vector2.zero;
        SmoothInput = Vector2.zero;
        transform.position = rail;
        transform.rotation = Quaternion.identity;
        currentSpeed = forwardSpeed;
        elapsed = forwardSpeed > 0f ? (targetPosition.z - startZ) / forwardSpeed : 0f;
        HasStopped = false;
        currentSpeed = forwardSpeed;
        WaveManager wm = FindObjectOfType<WaveManager>();
        if (wm != null) wm.OnPlayerRespawn(targetPosition.z);
    }
}