using System.Collections.Generic;
using UnityEngine;

public class KrampusSpawner : MonoBehaviour
{
    public Transform sled;                       // Found automatically
    public GameObject krampusPrefab;

    public float firstSpawnDelay = 10f;
    public float spawnInterval = 15f;            // Counted from when the previous one dies
    public int maxAlive = 1;
    public float spawnDistance = 45f;
    public Vector2 spawnRange = new Vector2(5f, 2.5f);

    float timer;
    readonly List<GameObject> alive = new List<GameObject>();

    void Start()
    {
        timer = spawnInterval - firstSpawnDelay;

        if (sled == null)
        {
            PlayerHealth ph = FindObjectOfType<PlayerHealth>();
            if (ph != null) sled = ph.transform;
        }
    }

    void Update()
    {
        if (sled == null || krampusPrefab == null) return;

        alive.RemoveAll(k => k == null);
        if (alive.Count >= maxAlive) return;

        timer += Time.deltaTime;
        if (timer < spawnInterval) return;
        timer = 0f;

        Vector3 pos = sled.position + new Vector3(
            Random.Range(-spawnRange.x, spawnRange.x),
            Random.Range(-spawnRange.y, spawnRange.y),
            spawnDistance);

        GameObject k = Instantiate(krampusPrefab, pos, Quaternion.identity);
        KrampusEnemy e = k.GetComponent<KrampusEnemy>();
        if (e != null) e.target = sled;
        alive.Add(k);
    }
}