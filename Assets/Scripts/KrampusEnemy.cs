using UnityEngine;

public class KrampusEnemy : MonoBehaviour, IDamageable
{
    enum State { Waiting, Attacking }

    [Header("Corner Position")]
    public Vector2 cornerOffset = new Vector2(7.5f, 4.2f);
    public float distanceAhead = 7f;
    public float modelYOffset = -1.2f;

    [Header("Timing & Damage")]
    public float waitTime = 2f;
    public float turnSpeed = 120f;
    public int attackDamage = 25;
    public float attackSpeed = 30f;
    public float hitRadius = 2.2f;

    [Header("Shots")]
    public bool vulnerableToShots = false;
    public int health = 60;

    [Header("Lighting & Effects")]
    public Color baseLightColor = new Color(1f, 0.94f, 0.85f);
    public Color warningColor = new Color(1f, 0.4f, 0.15f);
    public float minLightIntensity = 7f;
    public float maxLightIntensity = 15f;
    public float lightRange = 20f;
    public Vector3 keyLightOffset = new Vector3(0f, 1.8f, 2.2f);
    public GameObject appearEffectPrefab;
    public GameObject attackEffectPrefab;
    public GameObject deathEffectPrefab;
    public GameObject hitEffectPrefab;

    [Header("Power-Up Drop")]
    public GameObject shieldPowerUpPrefab;
    [Range(0f, 1f)] public float dropChance = 0.1f;

    [Header("Audio (optional)")]
    public AudioClip appearSfx;
    public AudioClip attackSfx;
    public AudioClip deathSfx;

    [HideInInspector] public Transform target;

    State state = State.Waiting;
    SledController sled;
    PlayerHealth playerHealth;
    Light keyLight;
    Light rimLight;
    Vector3 baseScale;
    Vector2 cornerSign;
    Vector2 activeCornerOffset;
    float lastRailZ;
    float timer;

    void Awake()
    {
        baseScale = transform.localScale;
        if (baseScale == Vector3.zero) baseScale = Vector3.one;
        transform.localScale = baseScale;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        GameObject keyGo = new GameObject("KrampusKeyLight");
        keyGo.transform.SetParent(transform, false);
        keyGo.transform.localPosition = keyLightOffset;
        keyLight = keyGo.AddComponent<Light>();
        keyLight.type = LightType.Point;
        keyLight.range = lightRange;
        keyLight.color = baseLightColor;
        keyLight.shadows = LightShadows.None;
        keyLight.intensity = minLightIntensity;

        GameObject rimGo = new GameObject("KrampusRimLight");
        rimGo.transform.SetParent(transform, false);
        rimGo.transform.localPosition = new Vector3(0f, 2.6f, -1.6f);
        rimLight = rimGo.AddComponent<Light>();
        rimLight.type = LightType.Point;
        rimLight.range = lightRange;
        rimLight.color = baseLightColor;
        rimLight.shadows = LightShadows.None;
        rimLight.intensity = minLightIntensity * 0.5f;
    }

    void Start()
    {
        if (target == null)
        {
            PlayerHealth ph = FindObjectOfType<PlayerHealth>();
            if (ph != null) target = ph.transform;
        }
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        sled = target.GetComponent<SledController>();
        playerHealth = target.GetComponent<PlayerHealth>();

        activeCornerOffset = cornerOffset;
        if (sled != null)
        {
            activeCornerOffset.x = Mathf.Min(cornerOffset.x, sled.moveRange.x * 0.85f);
            activeCornerOffset.y = Mathf.Min(cornerOffset.y, sled.moveRange.y * 0.85f);
        }

        PickCornerAwayFromSled();

        Vector3 railCenter = GetRailCenter();
        lastRailZ = railCenter.z;
        transform.position = GetCornerWorldPosition(railCenter, true);

        Vector3 initialLookDir = new Vector3(cornerSign.x * 0.5f, 0f, 1f);
        transform.rotation = Quaternion.LookRotation(initialLookDir);

        if (appearEffectPrefab != null)
        {
            GameObject fx = Instantiate(appearEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        if (appearSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(appearSfx);
    }

    Vector3 GetRailCenter()
    {
        if (sled != null)
            return target.position - new Vector3(sled.Offset.x, sled.Offset.y, 0f);

        return target.position;
    }

    void PickCornerAwayFromSled()
    {
        Vector2[] signs = new Vector2[]
        {
            new Vector2(-1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-1f, -1f),
            new Vector2(1f, -1f)
        };

        Vector2 currentOffset = sled != null ? sled.Offset : Vector2.zero;
        int closestIndex = 0;
        float closestDist = float.MaxValue;

        for (int i = 0; i < signs.Length; i++)
        {
            Vector2 c = new Vector2(signs[i].x * activeCornerOffset.x, signs[i].y * activeCornerOffset.y);
            float d = Vector2.Distance(currentOffset, c);
            if (d < closestDist)
            {
                closestDist = d;
                closestIndex = i;
            }
        }

        int chosen = (closestIndex + Random.Range(1, 4)) % 4;
        cornerSign = signs[chosen];
    }

    Vector3 GetCornerWorldPosition(Vector3 railCenter, bool applyModelOffset)
    {
        float x = railCenter.x + cornerSign.x * activeCornerOffset.x;
        float y = railCenter.y + cornerSign.y * activeCornerOffset.y + (applyModelOffset ? modelYOffset : 0f);
        float z = railCenter.z + distanceAhead;
        return new Vector3(x, y, z);
    }

    void LateUpdate()
    {
        if (target == null) return;

        timer += Time.deltaTime;
        Vector3 railCenter = GetRailCenter();

        switch (state)
        {
            case State.Waiting:
                UpdateWaiting(railCenter);
                break;
            case State.Attacking:
                UpdateAttacking(railCenter);
                break;
        }

        lastRailZ = railCenter.z;
    }

    void UpdateWaiting(Vector3 railCenter)
    {
        transform.position = GetCornerWorldPosition(railCenter, true);

        Vector3 toTarget = target.position - transform.position;
        if (toTarget.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toTarget);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        float urgency = Mathf.Clamp01(timer / waitTime);
        keyLight.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, urgency);
        keyLight.color = Color.Lerp(baseLightColor, warningColor, urgency);
        rimLight.intensity = Mathf.Lerp(minLightIntensity * 0.5f, maxLightIntensity * 0.6f, urgency);
        rimLight.color = Color.Lerp(baseLightColor, warningColor, urgency * 0.7f);

        if (IsHitBySled(railCenter))
        {
            Die();
            return;
        }

        if (timer >= waitTime)
            StartAttack();
    }

    void StartAttack()
    {
        state = State.Attacking;
        keyLight.intensity = maxLightIntensity * 1.2f;
        keyLight.color = warningColor;

        if (attackEffectPrefab != null)
        {
            GameObject fx = Instantiate(attackEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        if (attackSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(attackSfx);
    }

    void UpdateAttacking(Vector3 railCenter)
    {
        float forwardStep = railCenter.z - lastRailZ;
        transform.position += Vector3.forward * forwardStep;

        Vector3 dir = target.position - transform.position;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(dir);

        transform.position = Vector3.MoveTowards(transform.position, target.position, attackSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target.position) <= 1.5f)
        {
            if (playerHealth != null)
                playerHealth.TakeDamage(attackDamage);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayExplosion();

            if (hitEffectPrefab != null)
            {
                GameObject fx = Instantiate(hitEffectPrefab, transform.position, Quaternion.identity, target);
                Destroy(fx, 3f);
            }
            Destroy(gameObject);
        }
    }

    bool IsHitBySled(Vector3 railCenter)
    {
        Vector2 sledXY = sled != null ? sled.Offset : new Vector2(target.position.x - railCenter.x, target.position.y - railCenter.y);
        Vector2 cornerXY = new Vector2(cornerSign.x * activeCornerOffset.x, cornerSign.y * activeCornerOffset.y);
        return Vector2.Distance(sledXY, cornerXY) <= hitRadius;
    }

    public void TakeHit(int damage)
    {
        if (!vulnerableToShots) return;
        health -= damage;
        if (health <= 0)
        {
            Die();
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHit();
        }
    }

    void Die()
    {
        if (AudioManager.Instance != null)
        {
            if (deathSfx != null)
                AudioManager.Instance.PlaySFX(deathSfx);
            else
                AudioManager.Instance.PlayExplosion();
        }

        if (deathEffectPrefab != null)
        {
            GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        if (shieldPowerUpPrefab != null && Random.value <= dropChance)
        {
            Instantiate(shieldPowerUpPrefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}