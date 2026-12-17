using System.Collections;
using UnityEngine;

public class SledWeapons : MonoBehaviour
{
    [Header("References")]
    public Transform sled;                 // Found automatically by the Player tag
    public Camera cam;                     // Found automatically (MainCamera tag)
    public Transform muzzle;               // Optional: where shots come from
    public GameObject bombPrefab;          // Your gift model (if empty, uses a cube)
    public GameObject bombExplosionPrefab; // Explosion from the pack

    [Header("Aim")]
    public float aimDistance = 120f;       // Aim point when the mouse points at empty sky

    [Header("Laser (left click)")]
    public int laserDamage = 10;
    public float laserRange = 150f;
    public float laserFireRate = 0.12f;    // Seconds between shots while holding
    public float laserRadius = 0.5f;       // Forgiveness: higher = easier to hit
    public float beamWidth = 0.15f;
    public Color laserColor = new Color(1f, 0.2f, 0.2f);

    [Header("Bombs (right click)")]
    public int bombsPerBurst = 4;
    public float bombInterval = 0.08f;
    public float bombCooldown = 1.5f;
    public float bombSpeed = 35f;
    public float bombSpread = 3f;          // Random spread around the crosshair (meters)
    public int bombDamage = 40;
    public float bombRadius = 6f;
    public float bombScale = 1f;

    [Header("Crosshair")]
    public float crosshairSize = 48f;
    public Color crosshairColor = new Color(1f, 1f, 1f, 0.9f);

    LineRenderer beam;
    float beamTimer;
    float nextLaserTime;
    float nextBombTime;
    Texture2D crosshairTex;

    [Header("Ammo")]
    public int maxBombs = 12;
    public float bombRegenTime = 4f;        // Seconds to recover 1 bomb (0 = never)
    public bool drawCodeCrosshair = true;   // Turn off if you use your own crosshair image

    public int bombsLeft;
    float regenTimer;

    // 1 = just fired, 0 = ready
    public float BombCooldown01 =>
        bombCooldown <= 0f ? 0f : Mathf.Clamp01((nextBombTime - Time.time) / bombCooldown);

    [Header("Laser heat")]
    public float maxHeat = 100f;
    public float heatPerShot = 6f;          // With fire rate 0.12 s: ~2 s of continuous fire
    public float heatCooldownRate = 30f;    // Heat lost per second when not firing
    public float heatCooldownDelay = 0.5f;  // Pause after the last shot before cooling
    public float resumeAtFraction = 0.4f;   // After overheating, can fire again below this fraction

    public float heat;
    bool overheated;
    float lastLaserTime;

    [Header("Power Up")]
    public float boostedHeatPerShot = 3f; // Mitad de calor = doble de tiempo disparando
    float baseHeatPerShot;
    public bool HasLaserBoost { get; private set; }

    public float Heat01 => maxHeat <= 0f ? 0f : heat / maxHeat;
    public bool IsOverheated => overheated;

    void Start()
    {
        baseHeatPerShot = heatPerShot;
        if (sled == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) sled = p.transform;
            else Debug.LogWarning("SledWeapons: no object with tag Player found");
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) Debug.LogWarning("SledWeapons: no camera with the MainCamera tag");

        crosshairTex = MakeCrosshair();
        bombsLeft = maxBombs;
        beam = gameObject.AddComponent<LineRenderer>();
        beam.positionCount = 2;
        beam.useWorldSpace = true;
        beam.startWidth = beam.endWidth = beamWidth;
        beam.material = new Material(Shader.Find("Sprites/Default"));
        beam.startColor = beam.endColor = laserColor;
        beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beam.enabled = false;

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Confined;
    }

    void OnDestroy()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    void Update()
    {
        if (sled == null || cam == null) return;

        if (Input.GetMouseButton(0) && !overheated && Time.time >= nextLaserTime)
        {
            nextLaserTime = Time.time + laserFireRate;
            lastLaserTime = Time.time;
            FireLaser();

            heat += heatPerShot;
            if (heat >= maxHeat)
            {
                heat = maxHeat;
                overheated = true;   // Locked until it cools down
            }
        }

        if (Time.time > lastLaserTime + heatCooldownDelay)
            heat = Mathf.Max(0f, heat - heatCooldownRate * Time.deltaTime);

        if (overheated && heat <= maxHeat * resumeAtFraction)
            overheated = false;

        if (Input.GetMouseButton(1) && bombsLeft > 0 && Time.time >= nextBombTime)
        {
            nextBombTime = Time.time + bombCooldown;
            StartCoroutine(BombBurst());
        }

        if (bombRegenTime > 0f && bombsLeft < maxBombs)
        {
            regenTimer += Time.deltaTime;
            if (regenTimer >= bombRegenTime) { regenTimer = 0f; bombsLeft++; }
        }

        if (beamTimer > 0f)
        {
            beamTimer -= Time.deltaTime;
            if (beamTimer <= 0f) beam.enabled = false;
        }
    }

    // ---------- Aiming ----------

    Vector3 MuzzlePosition()
    {
        return muzzle != null ? muzzle.position : sled.position + Vector3.forward * 1.5f;
    }

    bool Ignored(Collider c)
    {
        if (c.transform.IsChildOf(sled)) return true;
        if (c.GetComponentInParent<GiftProjectile>() != null) return true;
        if (c.GetComponentInParent<BombProjectile>() != null) return true;
        return false;
    }

    // World point under the mouse: first thing the camera ray touches, or far away
    Vector3 GetAimPoint()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        float best = aimDistance;

        RaycastHit[] hits = Physics.RaycastAll(ray, aimDistance, ~0, QueryTriggerInteraction.Collide);
        foreach (RaycastHit h in hits)
        {
            if (Ignored(h.collider)) continue;
            if (h.distance < best) best = h.distance;
        }
        return ray.GetPoint(best);
    }

    // ---------- Laser ----------

    void FireLaser()
    {
        Vector3 origin = MuzzlePosition();
        Vector3 dir = (GetAimPoint() - origin).normalized;
        float length = laserRange;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayLaser();

        RaycastHit[] hits = Physics.SphereCastAll(origin, laserRadius, dir, laserRange, ~0,
                                                  QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit h in hits)
        {
            if (Ignored(h.collider)) continue;

            length = h.distance;
            IDamageable d = h.collider.GetComponentInParent<IDamageable>();
            if (d != null) d.TakeHit(laserDamage);
            break;
        }

        beam.SetPosition(0, origin);
        beam.SetPosition(1, origin + dir * length);
        beam.enabled = true;
        beamTimer = 0.06f;
    }

    // ---------- Bombs ----------

    IEnumerator BombBurst()
    {
        bombsLeft--;   // One shot per burst

        for (int i = 0; i < bombsPerBurst; i++)
        {
            SpawnBomb();
            yield return new WaitForSeconds(bombInterval);
        }
    }

    void SpawnBomb()
    {
        if (sled == null) return;

        Vector3 origin = MuzzlePosition() + Vector3.down * 0.3f;
        Vector3 target = GetAimPoint() + Random.insideUnitSphere * bombSpread;
        Vector3 dir = (target - origin).normalized;

        GameObject g = bombPrefab != null
            ? Instantiate(bombPrefab, origin, Quaternion.identity)
            : GameObject.CreatePrimitive(PrimitiveType.Cube);

        g.transform.position = origin;
        g.transform.localScale *= bombScale;

        if (!g.TryGetComponent(out BombProjectile bomb)) bomb = g.AddComponent<BombProjectile>();
        bomb.owner = sled;
        bomb.explosionPrefab = bombExplosionPrefab;
        bomb.radius = bombRadius;
        bomb.damage = bombDamage;
        bomb.Launch(dir * bombSpeed, target);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBombLaunch();
    }

    // ---------- Crosshair ----------

    void OnGUI()
    {
        if (!drawCodeCrosshair || crosshairTex == null) return;

        Vector2 m = Input.mousePosition;
        float s = crosshairSize;
        Rect r = new Rect(m.x - s / 2f, Screen.height - m.y - s / 2f, s, s);

        Color c = crosshairColor;
        if (Time.time < nextBombTime) c.a *= 0.45f; // Dimmed while bombs recharge
        GUI.color = c;
        GUI.DrawTexture(r, crosshairTex);
        GUI.color = Color.white;
    }

    Texture2D MakeCrosshair()
    {
        const int n = 64;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;

        Vector2 c = new Vector2(n / 2f - 0.5f, n / 2f - 0.5f);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                bool ring = d >= 20f && d <= 23f;
                bool dot = d <= 2.5f;
                bool tick = (Mathf.Abs(x - c.x) < 1.5f || Mathf.Abs(y - c.y) < 1.5f)
                            && d >= 12f && d <= 30f;
                t.SetPixel(x, y, (ring || dot || tick) ? Color.white : Color.clear);
            }
        }
        t.Apply();
        return t;
    }

    public void ActivateLaserBoost()
    {
        HasLaserBoost = true;
        heatPerShot = boostedHeatPerShot;
        heat = 0f;           // Enfría el arma al instante al recogerlo
        overheated = false;
    }

    public void ResetLaserBoost()
    {
        if (!HasLaserBoost) return;

        HasLaserBoost = false;
        heatPerShot = baseHeatPerShot;
    }
}