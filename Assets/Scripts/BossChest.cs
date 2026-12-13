using System.Collections;
using UnityEngine;

public class BossChest : MonoBehaviour, IDamageable
{
    enum Phase { Biting, Vulnerable, Dead }

    [Header("Position (distance from the camera)")]
    public float farDepth = 45f;          // Where it floats in phase 2
    public float biteDepth = 14f;         // Where it is during the bites
    public float moveSmoothTime = 0.5f;
    public float startDelay = 1.5f;

    [Header("Phase 1: bites")]
    public int bitesPerRound = 2;
    public Vector2 zoneMin = new Vector2(0.2f, 0.25f);   // Screen area where bites can land (0..1)
    public Vector2 zoneMax = new Vector2(0.8f, 0.75f);
    public float biteRadius = 0.14f;      // As a fraction of the screen height
    public float warnTime = 1.3f;         // Marked area before the bite
    public float biteHitDelay = 0.25f;    // Seconds from the animation start to the hit
    public float recoverTime = 0.8f;
    public int biteDamage = 25;
    public string biteTrigger = "Bite";
    public Color warnColor = new Color(1f, 0.15f, 0.1f);

    [Header("Phase 2: vulnerable")]
    public int maxHealth = 300;
    public float vulnerableTime = 10f;
    public float driftAmount = 0.12f;     // Side to side sway (screen fraction)

    [Header("Effects (optional)")]
    public GameObject biteEffectPrefab;
    public GameObject deathEffectPrefab;
    public UnityEngine.Events.UnityEvent onDefeated;

    [HideInInspector] public Transform target;   // Set by the WaveManager

    public int Health { get; private set; }
    public float Health01 => (float)Health / maxHealth;

    Phase phase = Phase.Biting;
    Camera cam;
    Animator animator;
    PlayerHealth playerHealth;

    Vector2 curPos = new Vector2(0.5f, 0.5f), targetPos = new Vector2(0.5f, 0.5f), posVel;
    float curDepth, targetDepth, depthVel;
    float swayTime;

    GameObject markerOuter, markerInner;
    Texture2D discTex;

    void Awake()
    {
        Health = maxHealth;
        animator = GetComponentInChildren<Animator>();
        curDepth = targetDepth = farDepth;
    }

    void Start()
    {
        if (target == null)
        {
            PlayerHealth ph = FindObjectOfType<PlayerHealth>();
            if (ph != null) target = ph.transform;
        }
        if (target != null) playerHealth = target.GetComponent<PlayerHealth>();

        cam = Camera.main;
        discTex = MakeDisc();
        PlaceBoss();
        StartCoroutine(Fight());
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || phase == Phase.Dead) return;

        Vector2 goal = targetPos;
        if (phase == Phase.Vulnerable)
        {
            swayTime += Time.deltaTime;
            goal.x += Mathf.Sin(swayTime * 1.3f) * driftAmount;
            goal.y += Mathf.Sin(swayTime * 0.9f) * driftAmount * 0.5f;
        }

        curPos = Vector2.SmoothDamp(curPos, goal, ref posVel, moveSmoothTime);
        curDepth = Mathf.SmoothDamp(curDepth, targetDepth, ref depthVel, moveSmoothTime * 1.5f);
        PlaceBoss();
    }

    void PlaceBoss()
    {
        if (cam == null) return;
        transform.position = cam.ViewportToWorldPoint(new Vector3(curPos.x, curPos.y, curDepth));

        Vector3 toCam = cam.transform.position - transform.position;
        if (toCam.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toCam);
    }

    // ---------- Fight ----------

    IEnumerator Fight()
    {
        yield return new WaitForSeconds(startDelay);

        while (phase != Phase.Dead)
        {
            // PHASE 1
            phase = Phase.Biting;
            targetDepth = biteDepth;
            targetPos = new Vector2(0.5f, 0.5f);
            yield return new WaitForSeconds(1.2f);

            Vector2 last = new Vector2(-1f, -1f);
            for (int i = 0; i < bitesPerRound; i++)
            {
                Vector2 zone = PickZone(last);
                last = zone;
                yield return Bite(zone);
            }

            // PHASE 2
            phase = Phase.Vulnerable;
            targetDepth = farDepth;
            targetPos = new Vector2(0.5f, 0.55f);
            yield return new WaitForSeconds(vulnerableTime);
        }
    }

    Vector2 PickZone(Vector2 avoid)
    {
        Vector2 z = Vector2.zero;
        for (int i = 0; i < 10; i++)
        {
            z = new Vector2(Random.Range(zoneMin.x, zoneMax.x), Random.Range(zoneMin.y, zoneMax.y));
            // The second bite lands somewhere clearly different
            if (avoid.x < 0f || Vector2.Distance(z, avoid) > biteRadius * 2.5f) break;
        }
        return z;
    }

    IEnumerator Bite(Vector2 zone)
    {
        ShowMarker(zone);
        targetPos = zone;                 // The boss moves over the area

        // Warning: the inner disc fills up
        float t = 0f;
        while (t < warnTime)
        {
            t += Time.deltaTime;
            UpdateMarker(zone, t / warnTime);
            yield return null;
        }

        if (animator != null && !string.IsNullOrEmpty(biteTrigger)) animator.SetTrigger(biteTrigger);
        yield return new WaitForSeconds(biteHitDelay);

        if (biteEffectPrefab != null)
        {
            Vector3 p = cam.ViewportToWorldPoint(new Vector3(zone.x, zone.y, biteDepth));
            Destroy(Instantiate(biteEffectPrefab, p, Quaternion.identity), 3f);
        }

        if (SledInside(zone) && playerHealth != null)
            playerHealth.TakeDamage(biteDamage);   // Ignored during the barrel roll

        HideMarker();
        yield return new WaitForSeconds(recoverTime);
    }

    // Is the sled inside the area, as seen on screen?
    bool SledInside(Vector2 zone)
    {
        if (target == null || cam == null) return false;
        Vector3 vp = cam.WorldToViewportPoint(target.position);
        if (vp.z <= 0f) return false;

        float dx = (vp.x - zone.x) * cam.aspect;
        float dy = vp.y - zone.y;
        return Mathf.Sqrt(dx * dx + dy * dy) <= biteRadius;
    }

    // ---------- Damage ----------

    public void TakeHit(int damage)
    {
        if (phase != Phase.Vulnerable) return;   // Only hurt while it is far away

        Health -= damage;
        if (Health <= 0) Die();
    }

    void Die()
    {
        phase = Phase.Dead;
        StopAllCoroutines();
        HideMarker();

        if (deathEffectPrefab != null)
            Destroy(Instantiate(deathEffectPrefab, transform.position, Quaternion.identity), 4f);

        onDefeated.Invoke();
        Destroy(gameObject);
    }

    // ---------- Area marker ----------

    float WorldRadius(float depth)
    {
        return biteRadius * 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }

    GameObject MakeQuad(string name)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Destroy(q.GetComponent<Collider>());
        Material m = new Material(Shader.Find("Sprites/Default"));
        m.mainTexture = discTex;
        q.GetComponent<Renderer>().material = m;
        q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return q;
    }

    void ShowMarker(Vector2 zone)
    {
        HideMarker();
        markerOuter = MakeQuad("BiteZone");
        markerInner = MakeQuad("BiteZoneFill");
        UpdateMarker(zone, 0f);
    }

    void UpdateMarker(Vector2 zone, float progress)
    {
        if (markerOuter == null || cam == null) return;

        float depth = biteDepth - 1f;    // Slightly in front of the boss
        Vector3 pos = cam.ViewportToWorldPoint(new Vector3(zone.x, zone.y, depth));
        float size = WorldRadius(depth) * 2f;

        markerOuter.transform.SetPositionAndRotation(pos, cam.transform.rotation);
        markerOuter.transform.localScale = Vector3.one * size;
        markerOuter.GetComponent<Renderer>().material.color =
            new Color(warnColor.r, warnColor.g, warnColor.b, 0.25f + 0.1f * Mathf.Sin(Time.time * 15f));

        markerInner.transform.SetPositionAndRotation(pos, cam.transform.rotation);
        markerInner.transform.localScale = Vector3.one * size * Mathf.Clamp01(progress);
        markerInner.GetComponent<Renderer>().material.color =
            new Color(warnColor.r, warnColor.g, warnColor.b, 0.55f);
    }

    void HideMarker()
    {
        if (markerOuter != null) Destroy(markerOuter);
        if (markerInner != null) Destroy(markerInner);
    }

    Texture2D MakeDisc()
    {
        const int n = 64;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        Vector2 c = new Vector2(n / 2f - 0.5f, n / 2f - 0.5f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c) / (n / 2f);
                float a = Mathf.Clamp01((1f - d) * 6f);          // Soft edge
                bool ring = d > 0.9f && d < 1f;                   // Brighter border
                t.SetPixel(x, y, new Color(1f, 1f, 1f, ring ? 1f : a));
            }
        t.Apply();
        return t;
    }

    void OnDestroy() { HideMarker(); }

    // ---------- Temporary health bar ----------

    void OnGUI()
    {
        if (phase == Phase.Dead) return;
        float w = 400f, h = 18f;
        Rect r = new Rect((Screen.width - w) / 2f, 20f, w, h);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = phase == Phase.Vulnerable ? Color.green : new Color(0.7f, 0.2f, 0.2f);
        GUI.DrawTexture(new Rect(r.x, r.y, w * Health01, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}