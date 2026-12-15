using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public enum EnemyType { Grinch, Jack, Krampus, Boss }

[System.Serializable]
public class SpawnGroup
{
    public EnemyType type = EnemyType.Grinch;
    public int count = 3;
    [Range(0f, 1f)] public float from = 0f;   // Where in the wave it starts spawning (0 = start, 1 = end)
    [Range(0f, 1f)] public float to = 1f;     // Where it stops (enemies are spread evenly between from and to)
}

[System.Serializable]
public class Wave
{
    public string name = "Wave";
    public float duration = 30f;              // Seconds this wave lasts
    public SpawnGroup[] groups;
}

[System.Serializable]
public class EnemyConfig
{
    public GameObject prefab;
    public float distance = 45f;                        // Distance ahead of the sled (Z)
    public Vector2 range = new Vector2(4f, 2f);         // Random X/Y offset
}

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    public Transform sled;                              // Found automatically
    public bool disableOldSpawners = true;

    [Header("Enemies")]
    public EnemyConfig grinch = new EnemyConfig { distance = 80f, range = new Vector2(6f, 4f) };
    public EnemyConfig jack = new EnemyConfig { distance = 45f, range = new Vector2(4f, 2f) };
    public EnemyConfig krampus = new EnemyConfig { distance = 25f, range = new Vector2(5f, 2.5f) };
    public EnemyConfig boss = new EnemyConfig();

    [Header("Level duration")]
    public float firstDelay = 3f;                       // Seconds before the first wave
    public bool fitToLevelDuration = false;             // Scale the waves so they add up to levelDuration
    public float levelDuration = 180f;                  // Total seconds of the level (only if fitToLevelDuration)

    [Header("Checkpoints")]
    public bool restartWaveFromStart = true;            // On respawn, the wave restarts from its beginning
    public float respawnDelay = 2f;                     // Pause before enemies come back after a respawn

    [Header("Waves")]
    public int startWave = 0;                           // For testing: start at this wave (0 = first)
    public bool loop = false;                           // Repeat the waves when they finish
    public Wave[] waves = new Wave[]
    {
        new Wave { name = "Grinchs", duration = 30f, groups = new[] {
            new SpawnGroup { type = EnemyType.Grinch, count = 10 } } },

        new Wave { name = "Jacks", duration = 30f, groups = new[] {
            new SpawnGroup { type = EnemyType.Jack, count = 2 } } },

        new Wave { name = "Krampus", duration = 40f, groups = new[] {
            new SpawnGroup { type = EnemyType.Krampus, count = 3 } } },

        new Wave { name = "Mix", duration = 60f, groups = new[] {
            new SpawnGroup { type = EnemyType.Grinch, count = 15 },
            new SpawnGroup { type = EnemyType.Jack, count = 2, from = 0.2f },
            new SpawnGroup { type = EnemyType.Krampus, count = 2, from = 0.4f } } },
    };

    [Header("Events")]
    public UnityEngine.Events.UnityEvent onLevelFinished;   // E.g. show "Level complete"

    [Header("Debug")]
    public bool debugKeys = true;       // F1 Grinch, F2 Jack, F3 Krampus, F4 skip wave
    public bool showLabel = true;

    public int CurrentWave { get; private set; }
    public float WaveTime { get; private set; }
    public float WaveDuration { get; private set; }
    public bool Finished { get; private set; }

    public TextMeshProUGUI waveText;
    struct Event { public float time; public EnemyType type; }

    readonly List<GameObject> alive = new List<GameObject>();
    bool skipRequested;
    Coroutine levelRoutine;
    float timeScale = 1f;
    int firstWaveIndex;
    float startZ;
    SledController sledController;

    public Transform railCenter;
    Vector2 initialSledXY;
    bool hasRailParent;

    void Start()
    {
        if (sled == null)
        {
            PlayerHealth ph = FindObjectOfType<PlayerHealth>();
            if (ph != null) sled = ph.transform;
            else Debug.LogWarning("WaveManager: no sled found (PlayerHealth)");
        }
        if (sled != null)
        {
            sledController = sled.GetComponent<SledController>();
            startZ = sled.position.z;
            hasRailParent = sled.parent != null;
            initialSledXY = hasRailParent
                ? new Vector2(sled.localPosition.x, sled.localPosition.y)
                : new Vector2(sled.position.x, sled.position.y);
        }

        if (disableOldSpawners)
        {
            foreach (var s in FindObjectsOfType<GrinchSpawner>()) s.enabled = false;
            foreach (var s in FindObjectsOfType<JackSpawner>()) s.enabled = false;
            foreach (var s in FindObjectsOfType<KrampusSpawner>()) s.enabled = false;
        }

        if (waves == null || waves.Length == 0) return;

        timeScale = (fitToLevelDuration && RawTotal() > 0f) ? levelDuration / RawTotal() : 1f;
        firstWaveIndex = Mathf.Clamp(startWave, 0, waves.Length - 1);

        levelRoutine = StartCoroutine(RunLevel(firstWaveIndex, 0f, firstDelay));
    }

    void Update()
    {
        if (debugKeys)
        {
            if (Input.GetKeyDown(KeyCode.F1)) Spawn(EnemyType.Grinch);
            if (Input.GetKeyDown(KeyCode.F2)) Spawn(EnemyType.Jack);
            if (Input.GetKeyDown(KeyCode.F3)) Spawn(EnemyType.Krampus);
            if (Input.GetKeyDown(KeyCode.F4)) skipRequested = true;
        }

        if (waveText != null)
        {
            waveText.gameObject.SetActive(showLabel);
            if (showLabel)
                waveText.text = Finished ? "LEVEL FINISHED!" : $"WAVE {CurrentWave + 1}";
        }
    }

    // Total seconds of all the waves, before scaling
    float RawTotal()
    {
        float total = 0f;
        foreach (Wave w in waves) total += w.duration;
        return total;
    }

    // ---------- Checkpoints ----------

    // Called by PlayerHealth after the sled has been teleported.
    // checkpointZ = Z of the place where the sled respawns.
    public void OnPlayerRespawn(float checkpointZ)
    {
        if (waves == null || waves.Length == 0) return;

        // How many seconds of level the sled had travelled when it reached that point
        float speed = sledController != null ? sledController.forwardSpeed : 15f;
        float sledTime = Mathf.Max(0f, (checkpointZ - startZ) / Mathf.Max(0.1f, speed));
        float levelTime = Mathf.Max(0f, sledTime - firstDelay);

        // Which wave was running at that moment
        int index = firstWaveIndex;
        float timeIn = 0f;
        float acc = 0f;
        for (int i = firstWaveIndex; i < waves.Length; i++)
        {
            float d = Mathf.Max(0.1f, waves[i].duration * timeScale);
            if (levelTime < acc + d) { index = i; timeIn = levelTime - acc; break; }
            acc += d;
            index = i;
            timeIn = d;
        }
        if (restartWaveFromStart) timeIn = 0f;

        ClearEnemies();
        Finished = false;

        if (levelRoutine != null) StopCoroutine(levelRoutine);
        levelRoutine = StartCoroutine(RunLevel(index, timeIn, respawnDelay));

        Debug.Log("WaveManager: respawn at z=" + checkpointZ + " -> wave " + (index + 1));
    }

    void ClearEnemies()
    {
        foreach (GameObject o in alive) if (o != null) Destroy(o);
        alive.Clear();
        foreach (var g in FindObjectsOfType<GiftProjectile>()) Destroy(g.gameObject);
    }

    // ---------- Waves ----------

    IEnumerator RunLevel(int i, float timeIn, float delay)
    {
        yield return null;
        yield return new WaitForSeconds(delay);

        while (true)
        {
            Wave w = waves[i];
            CurrentWave = i;
            WaveDuration = Mathf.Max(0.1f, w.duration * timeScale);
            WaveTime = Mathf.Min(timeIn, WaveDuration);
            timeIn = 0f;
            skipRequested = false;

            List<Event> events = BuildEvents(w);
            int next = 0;
            while (next < events.Count && events[next].time < WaveTime) next++;   // Skip what already "happened"

            while (WaveTime < WaveDuration && !skipRequested)
            {
                WaveTime += Time.deltaTime;

                while (next < events.Count && events[next].time <= WaveTime)
                {
                    Spawn(events[next].type);
                    next++;
                }
                yield return null;
            }

            if (skipRequested) ClearEnemies();

            i++;
            if (i >= waves.Length)
            {
                if (loop) i = 0;
                else
                {
                    Finished = true;
                    onLevelFinished.Invoke();
                    yield break;
                }
            }
        }
    }

    // Spreads each group's enemies evenly between "from" and "to" of the wave
    List<Event> BuildEvents(Wave w)
    {
        float duration = WaveDuration;
        List<Event> list = new List<Event>();

        if (w.groups != null)
            foreach (SpawnGroup g in w.groups)
            {
                float start = Mathf.Min(g.from, g.to) * duration;
                float end = Mathf.Max(g.from, g.to) * duration;
                float span = end - start;

                for (int n = 0; n < g.count; n++)
                {
                    float t = start + span * (n / (float)Mathf.Max(1, g.count));
                    list.Add(new Event { time = t, type = g.type });
                }
            }

        list.Sort((a, b) => a.time.CompareTo(b.time));
        return list;
    }

    // ---------- Spawning ----------

    void Spawn(EnemyType type)
    {
        if (sled == null) return;

        EnemyConfig c;
        switch (type)
        {
            case EnemyType.Grinch: c = grinch; break;
            case EnemyType.Jack: c = jack; break;
            case EnemyType.Krampus: c = krampus; break;
            default: c = boss; break;
        }

        if (c.prefab == null)
        {
            Debug.LogWarning("WaveManager: no prefab assigned for " + type);
            return;
        }

        Vector3 pos = sled.position + new Vector3(
            Random.Range(-c.range.x, c.range.x),
            Random.Range(-c.range.y, c.range.y),
            c.distance);

        Quaternion rot = type == EnemyType.Krampus
            ? Quaternion.identity
            : Quaternion.LookRotation(-Vector3.forward);

        GameObject go = Instantiate(c.prefab, pos, rot);

        switch (type)
        {
            case EnemyType.Grinch:
                var ge = go.GetComponent<GrinchEnemy>(); if (ge != null) ge.target = sled; break;
            case EnemyType.Jack:
                var je = go.GetComponent<JackEnemy>(); if (je != null) je.target = sled; break;
            case EnemyType.Krampus:
                var ke = go.GetComponent<KrampusEnemy>(); if (ke != null) ke.target = sled; break;
            case EnemyType.Boss:
                var be = go.GetComponent<BossChest>(); if (be != null) be.target = sled; break;
        }

        alive.Add(go);
    }

    int CountAlive()
    {
        alive.RemoveAll(o => o == null);
        return alive.Count;
    }

    public Vector3 GetRailCenterAtSled()
    {
        if (railCenter != null)
        {
            if (sled == null) return railCenter.position;
            float zOffset = Vector3.Dot(sled.position - railCenter.position, railCenter.forward);
            return railCenter.position + railCenter.forward * zOffset;
        }

        if (sled == null) return Vector3.zero;

        if (hasRailParent && sled.parent != null)
            return sled.parent.TransformPoint(new Vector3(initialSledXY.x, initialSledXY.y, sled.localPosition.z));

        return new Vector3(initialSledXY.x, initialSledXY.y, sled.position.z);
    }

    public void GetRailAxes(out Vector3 right, out Vector3 up, out Vector3 forward)
    {
        Transform basis = railCenter != null ? railCenter : (hasRailParent && sled != null ? sled.parent : null);
        if (basis != null)
        {
            right = basis.right;
            up = basis.up;
            forward = basis.forward;
        }
        else
        {
            right = Vector3.right;
            up = Vector3.up;
            forward = Vector3.forward;
        }
    }
}