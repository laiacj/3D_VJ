using UnityEngine;

public class JackSpawner : MonoBehaviour
{
    [Header("References")]
    public Transform Sleigh_Christmas;               // Found automatically by the Player tag
    public GameObject jackPrefab;

    [Header("Spawn settings")]
    public float firstSpawnDelay = 5f;
    public float spawnInterval = 8f;
    public float spawnDistance = 80f;    // How far ahead of the Sleigh_Christmas
    public Vector2 spawnRange = new Vector2(6f, 4f);

    float timer;

    void Start()
    {
        timer = spawnInterval - firstSpawnDelay;

        if (Sleigh_Christmas == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) Sleigh_Christmas = player.transform;
        }
    }

    void Update()
    {
        if (Sleigh_Christmas == null) return;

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

        GameObject jack = Instantiate(jackPrefab, Sleigh_Christmas.position + offset,
                                      Quaternion.LookRotation(-Vector3.forward));

        JackEnemy enemy = jack.GetComponent<JackEnemy>();
        if (enemy != null) enemy.target = Sleigh_Christmas;
    }
}