using UnityEngine;

public class GrinchEnemy : MonoBehaviour, IDamageable
{
    enum State { Spawning, Chasing, Vanishing }

    [Header("Death")]
    public GameObject explosionPrefab;
    public GameObject laserPowerUpPrefab;
    [Range(0f, 1f)] public float dropChance = 0.9f; //10% prob

    [Header("Appear")]
    public float appearTime = 0.5f;          // Seconds to pop in
    public GameObject appearEffectPrefab;    // Optional: smoke/poof

    [Header("Disappear")]
    public float lifetime = 15f;             // Seconds before it vanishes by itself
    public float disappearTime = 0.4f;       // Seconds to shrink away
    public GameObject disappearEffectPrefab; // Optional: smoke/poof

    [Header("Spawn")]
    public float minSpawnTime = 0.5f;
    public float spawnTurnSpeed = 1.5f;

    [Header("Chase pose")]
    public float headTilt = 90f;        // Use -90 if it flies feet first
    public float tiltTime = 0.8f;       // Seconds to lie down (higher = smoother)
    public float freezeAt = 0.95f;      // Freeze just before the clip loops

    [Header("Chase")]
    public float chaseSpeed = 22f;      // Keep it above the sled's forwardSpeed
    public float acceleration = 10f;
    public float turnSpeed = 2.5f;      // Lower = wider curves, easier to dodge

    [Header("Attack")]
    public int damage = 10;

    [Header("Health")]
    public int health = 20;   // 2 laser shots

    [Header("Audio (optional)")]
    public AudioClip appearSfx;
    public AudioClip vanishSfx;

    [HideInInspector] public Transform target; // Set by the spawner

    State state = State.Spawning;
    Animator animator;
    Transform model;
    Vector3 baseScale;
    float timer;
    float age;
    float vanishTimer;
    float currentSpeed;
    float tiltApplied;
    float tiltVelocity;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null) model = animator.transform;
        baseScale = transform.localScale;
        transform.localScale = Vector3.zero; // Starts invisible, grows in Update
    }

    void Start()
    {
        SpawnEffect(appearEffectPrefab);

        if (appearSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(appearSfx);
    }

    void Update()
    {
        age += Time.deltaTime;

        if (state == State.Vanishing)
        {
            UpdateVanishing();
            return;
        }

        UpdateAppearScale();

        if (target == null) return;

        // Vanish by itself after its lifetime
        if (age >= lifetime)
        {
            StartVanishing();
            return;
        }

        switch (state)
        {
            case State.Spawning:
                UpdateSpawning();
                break;
            case State.Chasing:
                UpdateChasing();
                break;
        }
    }

    // ---------- Appear / Disappear ----------

    void UpdateAppearScale()
    {
        if (age > appearTime)
        {
            transform.localScale = baseScale;
            return;
        }

        float t = Mathf.Clamp01(age / appearTime);
        transform.localScale = baseScale * EaseOutBack(t);
    }

    // Grows past 1 and settles back: a little bounce
    float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    void StartVanishing()
    {
        state = State.Vanishing;
        vanishTimer = 0f;
        SpawnEffect(disappearEffectPrefab);

        if (vanishSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(vanishSfx);
    }

    void UpdateVanishing()
    {
        vanishTimer += Time.deltaTime;
        float t = Mathf.Clamp01(vanishTimer / disappearTime);
        transform.localScale = baseScale * (1f - t * t); // Shrinks, faster at the end

        if (t >= 1f) Destroy(gameObject);
    }

    void SpawnEffect(GameObject prefab)
    {
        if (prefab == null) return;
        GameObject fx = Instantiate(prefab, transform.position, Quaternion.identity);
        Destroy(fx, 3f);
    }

    // ---------- Spawning phase ----------

    void UpdateSpawning()
    {
        FaceTarget(spawnTurnSpeed);
        timer += Time.deltaTime;

        if (timer >= minSpawnTime && AnimationFinished())
            FinishSpawn();
    }

    bool AnimationFinished()
    {
        if (animator == null) return true;
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        return info.normalizedTime >= freezeAt;
    }

    void FinishSpawn()
    {
        state = State.Chasing;

        if (animator == null) return;

        animator.speed = 0f; // Freeze on the last pose

        Vector3 center = GetVisualBounds().center;
        Vector3 delta = center - transform.position;
        transform.position += delta;
        model.position -= delta;
    }

    Bounds GetVisualBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    // ---------- Chasing phase ----------

    void UpdateChasing()
    {
        currentSpeed = Mathf.MoveTowards(currentSpeed, chaseSpeed, acceleration * Time.deltaTime);
        FaceTarget(turnSpeed);
        transform.position += transform.forward * currentSpeed * Time.deltaTime;

        ApplyTilt();
    }

    void ApplyTilt()
    {
        if (model == null || Mathf.Approximately(tiltApplied, headTilt)) return;

        float newTilt = Mathf.SmoothDamp(tiltApplied, headTilt, ref tiltVelocity, tiltTime);
        if (Mathf.Abs(headTilt - newTilt) < 0.05f) newTilt = headTilt;

        model.RotateAround(transform.position, transform.right, newTilt - tiltApplied);
        tiltApplied = newTilt;
    }

    void FaceTarget(float speed)
    {
        Vector3 dir = target.position - transform.position;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, speed * Time.deltaTime);
    }

    // ---------- Hit ----------

    void OnTriggerEnter(Collider other)
    {
        Hit(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        Hit(collision.collider);
    }

    void Hit(Collider other)
    {
        if (state == State.Vanishing) return; // Already leaving, can't hurt you

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        health.TakeDamage(damage);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        if (explosionPrefab != null)
        {
            GameObject fx = Instantiate(
                explosionPrefab,
                transform.position,
                Quaternion.identity,
                health.transform);

            Destroy(fx, 3f);
        }

        Destroy(gameObject);
    }

    public void TakeHit(int damage)
    {
        if (state == State.Vanishing) return;

        SpawnEffect(explosionPrefab);

        health -= damage;
        if (health > 0)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayHit();
            return;
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        if (explosionPrefab != null)
        {
            GameObject fx = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }
        Debug.Log($"Grinch muerto. Prefab asignado: {laserPowerUpPrefab != null}");

        if (laserPowerUpPrefab != null && Random.value <= dropChance)
        {
            GameObject p = Instantiate(laserPowerUpPrefab, transform.position, Quaternion.identity);
            Debug.Log($"PowerUp instanciado en: {p.transform.position}");
        }
        Destroy(gameObject);
    }
}