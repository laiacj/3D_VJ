using UnityEngine;

public class JackSpawner : MonoBehaviour
{
    [Header("References")]
    public Transform sled;               // Found automatically by the Player tag
    public GameObject jackPrefab;

    [Header("Spawn settings")]
    public float firstSpawnDelay = 5f;
    public float spawnInterval = 8f;
    public float spawnDistance = 45f;    // Same as Jack's "Distance"
    public Vector2 spawnRange = new Vector2(0f, 0f);

    float timer;
    bool spawned;

    void Start()
    {
        timer = spawnInterval - firstSpawnDelay;

        if (sled == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) sled = player.transform;
            else Debug.LogWarning("JackSpawner: no object with tag Player found");
        }

        if (jackPrefab == null)
            Debug.LogWarning("JackSpawner: Jack Prefab is empty");
    }

    void Update()
    {
        if (sled == null || jackPrefab == null || spawned) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            spawned = true;
            Spawn();
        }
    }

    void Spawn()
    {
        Debug.Log("JackSpawner: spawning Jack");

        Vector3 offset = new Vector3(
            Random.Range(-spawnRange.x, spawnRange.x),
            Random.Range(-spawnRange.y, spawnRange.y),
            spawnDistance);

        GameObject jack = Instantiate(jackPrefab, sled.position + offset,
                                      Quaternion.LookRotation(-Vector3.forward));

        JackEnemy enemy = jack.GetComponent<JackEnemy>();
        if (enemy != null) enemy.target = sled;
        else Debug.LogWarning("JackSpawner: the Jack prefab has no JackEnemy on its root");
    }
}