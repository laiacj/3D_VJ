using System.Collections;
using UnityEngine;

public class JackEnemy : MonoBehaviour, IDamageable
{
    [Header("Position relative to the sled")]
    public float distance = 45f;                       // Fixed distance ahead of the sled (Z)
    public Vector2 moveRange = new Vector2(6f, 3f);    // Where Jack can stand (X/Y around the rail center)
    public float moveSmoothTime = 0.8f;                // Higher = slower slide
    public float turnSpeed = 3f;

    [Header("Behaviour")]
    public float firstDelay = 2f;
    public int minThrowsPerMove = 2;
    public int maxThrowsPerMove = 3;
    public float throwCooldown = 2f;                   // Wait after each throw
    public float moveCooldown = 1.5f;                  // Wait after each move

    [Header("Throw")]
    public GameObject giftPrefab;
    public Transform throwPoint;                       // Optional: the hand. If empty, uses Jack's position
    public float throwReleaseDelay = 0.6f;             // Seconds into the animation when the gift leaves the hand
    public float giftSpeed = 35f;
    public float aimSpread = 1.5f;                     // Random error so it can be dodged
    public int damage = 10;
    public GameObject giftHitEffectPrefab;

    [Header("Animator")]
    public string throwTrigger = "Throw";
    public string moveTrigger = "Move";

    [Header("Health")]
    public int health = 100;
    public GameObject deathEffectPrefab;// Explosion when he dies
    public GameObject supplyRingPrefab;
    [Range(0f, 1f)] public float dropChance = 0.1f;

    [Header("Appear")]
    public float appearTime = 0.7f;              // Seconds to pop in
    public float appearSpin = 360f;              // Degrees of spin while appearing (0 = none)
    public GameObject appearEffectPrefab;        // Optional: smoke/poof from the pack

    [Header("Audio (optional)")]
    public AudioClip appearSfx;
    public AudioClip throwSfx;

    Vector3 baseScale;
    float age;

    [HideInInspector] public Transform target;        // Set by the spawner

    Animator animator;
    SledController sledController;
    Vector2 slot;           // Current position relative to the rail center
    Vector2 currentXY;
    Vector2 velocityXY;
    bool initialized;
    public float giftScale = 2f;

    void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.useGravity = false; rb.isKinematic = true; }

        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        baseScale = transform.localScale;
        transform.localScale = Vector3.zero;   // Starts invisible
    }

    void Start()
    {
        if (target != null) sledController = target.GetComponent<SledController>();
        if (appearEffectPrefab != null)
        {
            GameObject fx = Instantiate(appearEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        if (appearSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(appearSfx);

        StartCoroutine(Behaviour());
    }

    Vector3 RailCenter()
    {
        Vector2 o = sledController != null ? sledController.Offset : Vector2.zero;
        return target.position - new Vector3(o.x, o.y, 0f);
    }

    void Update()
    {
        if (target == null) return;
        UpdateAppear();
        Vector3 rail = RailCenter();

        if (!initialized)
        {
            currentXY = new Vector2(transform.position.x, transform.position.y);
            initialized = true;
        }

        // X/Y slide smoothly to the slot; Z is exact so the distance never changes
        Vector2 targetXY = new Vector2(rail.x + slot.x, rail.y + slot.y);
        currentXY = Vector2.SmoothDamp(currentXY, targetXY, ref velocityXY, moveSmoothTime);
        transform.position = new Vector3(currentXY.x, currentXY.y, target.position.z + distance);

        // Always look at the sled
        Vector3 dir = target.position - transform.position;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }
    }

    IEnumerator Behaviour()
    {
        yield return new WaitForSeconds(Mathf.Max(firstDelay, appearTime));

        while (true)
        {
            if (target == null) yield break;

            int throws = Random.Range(minThrowsPerMove, maxThrowsPerMove + 1);
            for (int i = 0; i < throws; i++)
            {
                Trigger(throwTrigger);
                yield return new WaitForSeconds(throwReleaseDelay);
                ThrowGift();
                yield return new WaitForSeconds(throwCooldown);
            }

            PickNewSlot();
            Trigger(moveTrigger);
            yield return new WaitForSeconds(moveCooldown);
        }
    }

    void PickNewSlot()
    {
        // Try to pick a spot that's clearly different from the current one
        for (int i = 0; i < 10; i++)
        {
            Vector2 s = new Vector2(
                Random.Range(-moveRange.x, moveRange.x),
                Random.Range(-moveRange.y, moveRange.y));
            if (Vector2.Distance(s, slot) > moveRange.x * 0.5f || i == 9)
            {
                slot = s;
                return;
            }
        }
    }

    void Trigger(string name)
    {
        if (animator != null && !string.IsNullOrEmpty(name)) animator.SetTrigger(name);
    }

    void ThrowGift()
    {
        if (target == null || giftPrefab == null) return;

        Vector3 origin = throwPoint != null ? throwPoint.position : transform.position;
        Vector3 aim = PredictSledPosition(origin) + Random.insideUnitSphere * aimSpread;

        GameObject g = Instantiate(giftPrefab, origin, Quaternion.identity);
        g.transform.localScale *= giftScale;
        if (!g.TryGetComponent(out GiftProjectile gift)) gift = g.AddComponent<GiftProjectile>();

        gift.hitEffectPrefab = giftHitEffectPrefab;
        gift.Launch((aim - origin).normalized * giftSpeed, damage);

        if (throwSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(throwSfx);
    }

    // Aim where the sled will be when the gift arrives
    Vector3 PredictSledPosition(Vector3 origin)
    {
        float speed = sledController != null ? sledController.forwardSpeed : 0f;
        Vector3 predicted = target.position;
        for (int i = 0; i < 4; i++)
        {
            float t = Vector3.Distance(origin, predicted) / giftSpeed;
            predicted = target.position + Vector3.forward * speed * t;
        }
        return predicted;
    }

    public void TakeHit(int amount)
    {
        health -= amount;
        if (health > 0)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayHit();

            if (deathEffectPrefab != null)
            {
                GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
                Destroy(fx, 3f);
            }
            return;
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        if (deathEffectPrefab != null)
        {
            GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        if (supplyRingPrefab != null && Random.value <= dropChance)
        {
            Instantiate(supplyRingPrefab, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }

    void UpdateAppear()
    {
        if (age >= appearTime) return;

        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / appearTime);
        transform.localScale = baseScale * EaseOutBack(t);

        if (t >= 1f) transform.localScale = baseScale;
    }

    // Grows past 1 and settles back: a little bounce
    float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}