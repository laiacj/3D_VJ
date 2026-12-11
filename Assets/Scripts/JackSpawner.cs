using System.Collections.Generic;
using UnityEngine;

public class JackSpawner : MonoBehaviour
{
    [Header("References")]
    public Transform sled;               // Found automatically by the Player tag
    public GameObject jackPrefab;

    [Header("Spawn settings")]
    public float firstSpawnDelay = 5f;
    public float spawnInterval = 8f;     // Seconds between spawns
    public int maxAlive = 1;             // Max Jacks at the same time
    public float spawnDistance = 45f;    // Same as Jack's "Distance"
    public Vector2 spawnRange = new Vector2(4f, 2f);  // Random start position (X/Y)

    float timer;
    readonly List<GameObject> alive = new List<GameObject>();

    void Start()
    {
        timer = spawnInterval - firstSpawnDelay;

        if (sled == null)
        {
            PlayerHealth ph = FindObjectOfType<PlayerHealth>();
            if (ph != null) sled = ph.transform;
            else Debug.LogWarning("JackSpawner: no sled found (PlayerHealth)");
        }

        if (jackPrefab == null)
            Debug.LogWarning("JackSpawner: Jack Prefab is empty");
    }

    void Update()
    {
        if (sled == null || jackPrefab == null) return;

        // Forget Jacks that have died
        alive.RemoveAll(j => j == null);

        // Only count time while there is room for another Jack
        if (alive.Count >= maxAlive) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            Spawn();
        }
    }

    void Spawn()
    {
        Vector3 offset = new Vector3(
            Random.Range(-spawnRange.x, spawnRange.x),
            Random.Range(-spawnRange.y, spawnRange.y),
            spawnDistance);

        GameObject jack = Instantiate(jackPrefab, sled.position + offset,
                                      Quaternion.LookRotation(-Vector3.forward));

        JackEnemy enemy = jack.GetComponent<JackEnemy>();
        if (enemy != null) enemy.target = sled;
        else Debug.LogWarning("JackSpawner: the Jack prefab has no JackEnemy on its root");

        alive.Add(jack);
    }
}