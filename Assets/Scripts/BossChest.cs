using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BossChest : MonoBehaviour, IDamageable
{
    enum Phase { Biting, Vulnerable, Dead }

    [Header("Position")]
    public float farAhead = 35f;
    public float biteAhead = 0.5f;
    public float idleScreenY = 0.65f;
    public float biteYOffset = 0f;
    public float moveSmoothTime = 0.5f;
    public float lungeSmoothTime = 0.09f;
    public float startDelay = 1.5f;
    public float modelYaw = 0f;

    [Header("Phase 1: bites")]
    public int bitesPerRound = 2;
    public Vector2 zoneMin = new Vector2(0.2f, 0.25f);
    public Vector2 zoneMax = new Vector2(0.8f, 0.75f);
    public float biteRadius = 0.14f;
    public float warnTime = 1.3f;
    public float biteHitDelay = 0.28f;
    public float biteHoldTime = 0.22f;
    public float recoverTime = 0.8f;
    public int biteDamage = 25;
    public string biteTrigger = "Bite";
    public Color warnColor = new Color(1f, 0.12f, 0.08f);
    [Range(0f, 1f)] public float warnOuterAlpha = 0.65f;
    [Range(0f, 1f)] public float warnInnerAlpha = 0.88f;

    [Header("Phase 2: vulnerable")]
    public int maxHealth = 300;
    public float vulnerableTime = 10f;
    public float driftAmount = 0.12f;

    [Header("Effects (optional)")]
    public GameObject biteEffectPrefab;
    public GameObject deathEffectPrefab;
    public UnityEngine.Events.UnityEvent onDefeated;
    public string victorySceneName = "Victory";
    public float victoryDelay = 3f;

    [Header("Audio (optional)")]
    public AudioClip biteSfx;
    public AudioClip loopSfx;
    [Range(0f, 1f)] public float loopVolume = 0.6f;
    public AudioClip deathSfx;
    [Range(0f, 1f)] public float deathVolume = 1f;
    public bool stopMusicOnDeath = true;

    [HideInInspector] public Transform target;

    public int Health { get; private set; }
    public float Health01 => (float)Health / maxHealth;

    Phase phase = Phase.Biting;
    Camera cam;
    Animator animator;
    PlayerHealth playerHealth;
    bool bossMusicStarted;
    AudioSource loopSource;

    Vector2 curPos = new Vector2(0.5f, 0.5f), targetPos = new Vector2(0.5f, 0.5f), posVel;
    float curDepth, targetDepth, depthVel;
    float posSmooth, depthSmooth;
    float swayTime;

    GameObject markerOuter, markerInner;
    Texture2D discTex;

    void Awake()
    {
        Health = maxHealth;
        animator = GetComponentInChildren<Animator>();
        posSmooth = moveSmoothTime;
        depthSmooth = moveSmoothTime * 1.5f;
    }

    void Start()
    {
        if (target == null)
        {
            PlayerHealth ph = FindObjectOfType<PlayerHealth>();
            if (ph != null) target = ph.transform;
        }
        if (target != null) playerHealth = target.GetComponent<PlayerHealth>();

        FindCamera();
        if (cam == null)
        {
            Debug.LogWarning("BossChest: no camera found (needs the FollowPlayer script on it)");
            return;
        }

        curPos = targetPos = new Vector2(0.5f, idleScreenY);
        curDepth = targetDepth = FarDepth();
        discTex = MakeDisc();
        PlaceBoss();
        StartCoroutine(Fight());
        StartLoopAudio();

        if (!bossMusicStarted && AudioManager.Instance != null)
        {
            bossMusicStarted = true;
            AudioManager.Instance.PlayBossMusic();
        }
    }

    void FindCamera()
    {
        if (cam != null) return;

        FollowPlayer fp = FindObjectOfType<FollowPlayer>();
        if (fp != null) cam = fp.GetComponent<Camera>();

        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (cam == null || phase == Phase.Dead) return;

        if (loopSource != null)
            loopSource.volume = loopVolume;

        Vector2 goal = targetPos;
        if (phase == Phase.Vulnerable)
        {
            swayTime += Time.deltaTime;
            goal.x += Mathf.Sin(swayTime * 1.3f) * driftAmount;
            goal.y += Mathf.Sin(swayTime * 0.9f) * driftAmount * 0.5f;
        }

        curPos = Vector2.SmoothDamp(curPos, goal, ref posVel, posSmooth);
        curDepth = Mathf.SmoothDamp(curDepth, targetDepth, ref depthVel, depthSmooth);
        PlaceBoss();
    }

    void PlaceBoss()
    {
        if (cam == null) return;
        transform.position = cam.ViewportToWorldPoint(new Vector3(curPos.x, curPos.y, curDepth));

        Vector3 toCam = cam.transform.position - transform.position;
        if (toCam.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(toCam) * Quaternion.Euler(0f, modelYaw, 0f);
    }

    void SetNormalMovement()
    {
        posSmooth = moveSmoothTime;
        depthSmooth = moveSmoothTime * 1.5f;
    }

    IEnumerator Fight()
    {
        yield return new WaitForSeconds(startDelay);

        while (phase != Phase.Dead)
        {
            phase = Phase.Biting;
            targetDepth = FarDepth();
            targetPos = new Vector2(0.5f, idleScreenY);
            yield return new WaitForSeconds(0.6f);

            Vector2 last = new Vector2(-1f, -1f);
            for (int i = 0; i < bitesPerRound; i++)
            {
                Vector2 zone = PickZone(last);
                last = zone;
                yield return Bite(zone);
            }

            phase = Phase.Vulnerable;
            SetNormalMovement();
            targetDepth = FarDepth();
            targetPos = new Vector2(0.5f, idleScreenY);
            yield return new WaitForSeconds(vulnerableTime);
        }
    }

    Vector2 PickZone(Vector2 avoid)
    {
        Vector2 z = Vector2.zero;
        for (int i = 0; i < 10; i++)
        {
            z = new Vector2(Random.Range(zoneMin.x, zoneMax.x), Random.Range(zoneMin.y, zoneMax.y));
            if (avoid.x < 0f || Vector2.Distance(z, avoid) > biteRadius * 2.5f) break;
        }
        return z;
    }

    IEnumerator Bite(Vector2 zone)
    {
        ShowMarker(zone);

        SetNormalMovement();
        targetDepth = FarDepth();
        targetPos = new Vector2(zone.x, idleScreenY);

        float t = 0f;
        while (t < warnTime)
        {
            t += Time.deltaTime;
            UpdateMarker(zone, t / warnTime);
            yield return null;
        }

        posSmooth = lungeSmoothTime;
        depthSmooth = lungeSmoothTime;
        targetPos = new Vector2(zone.x, zone.y + biteYOffset);
        targetDepth = BiteDepth();

        if (animator != null && !string.IsNullOrEmpty(biteTrigger))
            animator.SetTrigger(biteTrigger);

        yield return new WaitForSeconds(biteHitDelay);

        if (biteSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(biteSfx);

        if (biteEffectPrefab != null)
        {
            Vector3 p = cam.ViewportToWorldPoint(new Vector3(zone.x, zone.y, BiteDepth()));
            Destroy(Instantiate(biteEffectPrefab, p, Quaternion.identity), 3f);
        }

        if (SledInside(zone) && playerHealth != null)
            playerHealth.TakeDamage(biteDamage);

        HideMarker();
        yield return new WaitForSeconds(biteHoldTime);

        SetNormalMovement();
        targetDepth = FarDepth();
        targetPos = new Vector2(0.5f, idleScreenY);
        yield return new WaitForSeconds(recoverTime);
    }

    bool SledInside(Vector2 zone)
    {
        if (target == null || cam == null) return false;
        Vector3 vp = cam.WorldToViewportPoint(target.position);
        if (vp.z <= 0f) return false;

        float dx = (vp.x - zone.x) * cam.aspect;
        float dy = vp.y - zone.y;
        return Mathf.Sqrt(dx * dx + dy * dy) <= biteRadius;
    }

    float SledDepth()
    {
        if (cam == null || target == null) return 10f;
        return Vector3.Dot(target.position - cam.transform.position, cam.transform.forward);
    }

    float BiteDepth() { return SledDepth() + biteAhead; }
    float FarDepth() { return SledDepth() + farAhead; }

    public void TakeHit(int damage)
    {
        if (phase != Phase.Vulnerable) return;

        Health -= damage;
        if (Health <= 0)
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
        if (phase == Phase.Dead) return; // Evita que se llame dos veces
        phase = Phase.Dead;
        StopAllCoroutines();
        StopLoopAudio();
        HideMarker();

        if (AudioManager.Instance != null)
        {
            if (deathSfx != null)
                AudioManager.Instance.PlaySFX(deathSfx, deathVolume);
            else
                AudioManager.Instance.PlayExplosion();

            if (stopMusicOnDeath)
                AudioManager.Instance.StopMusic();
        }

        if (deathEffectPrefab != null)
            Destroy(Instantiate(deathEffectPrefab, transform.position, Quaternion.identity), 4f);

        onDefeated.Invoke();

        // Oculta visualmente el cofre y desactiva sus colisiones (incluyendo hijos)
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        // Espera victoryDelay segundos y cambia a la escena Victory
        Invoke(nameof(LoadVictoryScene), victoryDelay);
    }

    void LoadVictoryScene()
    {
        SceneManager.LoadScene(victorySceneName);
    }

    void StartLoopAudio()
    {
        if (loopSfx == null || phase == Phase.Dead) return;

        loopSource = gameObject.AddComponent<AudioSource>();
        loopSource.clip = loopSfx;
        loopSource.loop = true;
        loopSource.playOnAwake = false;
        loopSource.spatialBlend = 0f;
        loopSource.volume = loopVolume;
        loopSource.Play();
    }

    void StopLoopAudio()
    {
        if (loopSource != null && loopSource.isPlaying)
            loopSource.Stop();
    }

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

        float depth = Mathf.Max(cam.nearClipPlane + 0.5f, SledDepth());
        Vector3 pos = cam.ViewportToWorldPoint(new Vector3(zone.x, zone.y, depth));
        float size = WorldRadius(depth) * 2f;

        float outerA = Mathf.Clamp01(warnOuterAlpha + 0.12f * Mathf.Sin(Time.time * 15f));
        markerOuter.transform.SetPositionAndRotation(pos, cam.transform.rotation);
        markerOuter.transform.localScale = Vector3.one * size;
        markerOuter.GetComponent<Renderer>().material.color =
            new Color(warnColor.r, warnColor.g, warnColor.b, outerA);

        markerInner.transform.SetPositionAndRotation(pos, cam.transform.rotation);
        markerInner.transform.localScale = Vector3.one * size * Mathf.Clamp01(progress);
        markerInner.GetComponent<Renderer>().material.color =
            new Color(warnColor.r, warnColor.g, warnColor.b, warnInnerAlpha);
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
                float a = Mathf.Clamp01((1f - d) * 10f);
                bool ring = d > 0.88f && d < 1f;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, ring ? 1f : a));
            }
        t.Apply();
        return t;
    }

    void OnDestroy()
    {
        HideMarker();
        StopLoopAudio();
    }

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