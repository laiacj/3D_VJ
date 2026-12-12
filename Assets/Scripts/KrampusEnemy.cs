using UnityEngine;

public class KrampusEnemy : MonoBehaviour, IDamageable
{
    enum State { Fleeing, Telegraph, Spinning, Vulnerable }

    [Header("Flight")]
    public float speedBelowSled = 3f;        // Slightly slower than the sled
    public Vector2 moveRange = new Vector2(6f, 3f);
    public float moveSmoothTime = 0.6f;
    public float repositionInterval = 2f;    // How often it changes its X/Y spot
    public float escapeBehind = 20f;         // Disappears if you pass it by this much

    [Header("Evasive spin")]
    public float warnTime = 1f;              // Spins when you'd reach it in this many seconds
    public float contactMargin = 3f;         // Roughly the sum of both hitbox depths
    public float telegraphTime = 0.4f;       // Warning before the spin
    public float spinDuration = 0.8f;
    public float vulnerableTime = 1.5f;      // Window to ram it
    public float spinCooldown = 3f;

    [Header("Contact")]
    public int contactDamage = 20;
    public float knockBack = 30f;            // Push backwards (initial speed)
    public float knockSide = 8f;             // Push sideways

    [Header("Health / shots")]
    public bool vulnerableToShots = false;   // Only rammable by default
    public int health = 60;

    [Header("Visuals")]
    public float trailRadius = 1.2f;
    public Color warningColor = new Color(1f, 0.25f, 0.1f);
    public Color vulnerableColor = new Color(0.3f, 1f, 0.4f);
    public GameObject telegraphEffectPrefab;     // Optional (pack)
    public GameObject vulnerableEffectPrefab;    // Optional (pack)
    public GameObject deathEffectPrefab;         // Optional (pack)

    [HideInInspector] public Transform target;   // Set by the spawner (or found automatically)

    State state = State.Fleeing;
    SledController sled;
    Transform pivot;
    Light fxLight;
    TrailRenderer[] trails;
    GameObject activeEffect;

    Vector2 slot, currentXY, velocityXY;
    float stateTimer, repositionTimer, nextSpinTime, nextContactTime;

    void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Pivot that spins: all the model children go inside it
        pivot = new GameObject("SpinPivot").transform;
        pivot.SetParent(transform, false);
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform c = transform.GetChild(i);
            if (c != pivot) c.SetParent(pivot, true);
        }

        CreateLight();
        CreateTrails();
    }

    void Start()
    {
        if (target == null)
        {
            PlayerHealth ph = FindObjectOfType<PlayerHealth>();
            if (ph != null) target = ph.transform;
        }
        if (target != null) sled = target.GetComponent<SledController>();

        currentXY = new Vector2(transform.position.x, transform.position.y);
        PickSlot();
        nextSpinTime = Time.time + 1f;
    }

    void Update()
    {
        if (target == null) return;

        MoveForwardAndDodge();
        UpdateState();
        UpdateLight();

        // Passed by the sled: it got away
        if (transform.position.z < target.position.z - escapeBehind)
            Destroy(gameObject);
    }

    // ---------- Movement ----------

    float SledSpeed() { return sled != null ? sled.forwardSpeed : 15f; }
    float OwnSpeed() { return Mathf.Max(0f, SledSpeed() - speedBelowSled); }

    void MoveForwardAndDodge()
    {
        Vector2 o = sled != null ? sled.Offset : Vector2.zero;
        Vector2 rail = new Vector2(target.position.x - o.x, target.position.y - o.y);

        if (state == State.Fleeing)
        {
            repositionTimer += Time.deltaTime;
            if (repositionTimer >= repositionInterval) { repositionTimer = 0f; PickSlot(); }
        }

        currentXY = Vector2.SmoothDamp(currentXY, rail + slot, ref velocityXY, moveSmoothTime);
        transform.position = new Vector3(currentXY.x, currentXY.y,
                                         transform.position.z + OwnSpeed() * Time.deltaTime);
        transform.rotation = Quaternion.identity;
    }

    // Picks a spot away from where the sled currently is
    void PickSlot()
    {
        Vector2 sledOff = sled != null ? sled.Offset : Vector2.zero;
        for (int i = 0; i < 8; i++)
        {
            Vector2 s = new Vector2(Random.Range(-moveRange.x, moveRange.x),
                                    Random.Range(-moveRange.y, moveRange.y));
            if (Vector2.Distance(s, sledOff) > moveRange.x * 0.6f || i == 7)
            {
                slot = s;
                return;
            }
        }
    }

    // ---------- States ----------

    void UpdateState()
    {
        stateTimer += Time.deltaTime;

        switch (state)
        {
            case State.Fleeing:
                if (Time.time >= nextSpinTime && AboutToBeReached())
                    EnterState(State.Telegraph);
                break;

            case State.Telegraph:
                if (stateTimer >= telegraphTime) EnterState(State.Spinning);
                break;

            case State.Spinning:
                float t = Mathf.Clamp01(stateTimer / spinDuration);
                pivot.localRotation = Quaternion.Euler(0f, 360f * Mathf.SmoothStep(0f, 1f, t), 0f);
                if (t >= 1f) EnterState(State.Vulnerable);
                break;

            case State.Vulnerable:
                if (stateTimer >= vulnerableTime) EnterState(State.Fleeing);
                break;
        }
    }

    bool AboutToBeReached()
    {
        float gap = transform.position.z - target.position.z;
        float closing = SledSpeed() - OwnSpeed();
        if (gap <= 0f || closing < 0.1f) return false;

        float timeToReach = (gap - contactMargin) / closing;
        return timeToReach <= warnTime;
    }

    void EnterState(State next)
    {
        state = next;
        stateTimer = 0f;
        ClearEffect();

        switch (next)
        {
            case State.Telegraph:
                SetTrails(true);
                activeEffect = Spawn(telegraphEffectPrefab, true);
                break;

            case State.Spinning:
                break;

            case State.Vulnerable:
                pivot.localRotation = Quaternion.identity;
                SetTrails(false);
                activeEffect = Spawn(vulnerableEffectPrefab, true);
                break;

            case State.Fleeing:
                pivot.localRotation = Quaternion.identity;
                SetTrails(false);
                nextSpinTime = Time.time + spinCooldown;
                repositionTimer = 0f;
                PickSlot();
                break;
        }
    }

    // ---------- Contact ----------

    void OnTriggerEnter(Collider other) { Contact(other); }
    void OnTriggerStay(Collider other) { Contact(other); }

    void Contact(Collider other)
    {
        PlayerHealth ph = other.GetComponentInParent<PlayerHealth>();
        if (ph == null) return;

        // Ramming it right after the spin kills it, even during a barrel roll
        if (state == State.Vulnerable) { Die(); return; }

        if (ph.invulnerable) return;                 // Barrel roll: goes through the spin
        if (Time.time < nextContactTime) return;
        nextContactTime = Time.time + 1f;

        ph.TakeDamage(contactDamage);

        SledController s = ph.GetComponent<SledController>();
        if (s != null)
        {
            float side = Mathf.Sign(ph.transform.position.x - transform.position.x);
            if (side == 0f) side = 1f;
            s.Knockback(new Vector3(side * knockSide, 0f, -knockBack));
        }
    }

    public void TakeHit(int damage)
    {
        if (!vulnerableToShots) return;
        health -= damage;
        if (health <= 0) Die();
    }

    void Die()
    {
        if (deathEffectPrefab != null)
        {
            GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }
        Destroy(gameObject);
    }

    // ---------- Visuals ----------

    void CreateLight()
    {
        GameObject go = new GameObject("KrampusLight");
        go.transform.SetParent(transform, false);
        fxLight = go.AddComponent<Light>();
        fxLight.type = LightType.Point;
        fxLight.range = 10f;
        fxLight.intensity = 0f;
        fxLight.shadows = LightShadows.None;
        fxLight.enabled = false;
    }

    void UpdateLight()
    {
        if (fxLight == null) return;

        switch (state)
        {
            case State.Telegraph:
                fxLight.enabled = true;
                fxLight.color = warningColor;
                fxLight.intensity = 2f + 6f * Mathf.PingPong(Time.time * 14f, 1f);  // Blinks
                break;
            case State.Spinning:
                fxLight.enabled = true;
                fxLight.color = warningColor;
                fxLight.intensity = 6f;
                break;
            case State.Vulnerable:
                fxLight.enabled = true;
                fxLight.color = vulnerableColor;
                fxLight.intensity = 5f + 2f * Mathf.Sin(Time.time * 10f);
                break;
            default:
                fxLight.enabled = false;
                break;
        }
    }

    void CreateTrails()
    {
        trails = new TrailRenderer[2];
        Material mat = new Material(Shader.Find("Sprites/Default"));

        for (int i = 0; i < 2; i++)
        {
            GameObject go = new GameObject("SpinTrail" + i);
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = new Vector3(i == 0 ? trailRadius : -trailRadius, 0.5f, 0f);

            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.material = mat;
            tr.time = 0.35f;
            tr.startWidth = 0.5f;
            tr.endWidth = 0f;
            tr.startColor = new Color(warningColor.r, warningColor.g, warningColor.b, 0.9f);
            tr.endColor = new Color(warningColor.r, warningColor.g, warningColor.b, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.emitting = false;
            trails[i] = tr;
        }
    }

    void SetTrails(bool on)
    {
        foreach (TrailRenderer t in trails) if (t != null) t.emitting = on;
    }

    GameObject Spawn(GameObject prefab, bool follow)
    {
        if (prefab == null) return null;
        return Instantiate(prefab, transform.position, Quaternion.identity, follow ? transform : null);
    }

    void ClearEffect()
    {
        if (activeEffect != null) Destroy(activeEffect);
        activeEffect = null;
    }
}