using UnityEngine;

public class GrinchSpawner : MonoBehaviour
{
    [Header("References")]
    public Transform sled;               // The player's sled
    public GameObject grinchPrefab;

    [Header("Spawn settings")]
    public float spawnInterval = 5f;   // Seconds between spawns
    public float spawnDistance = 80f;    // How far ahead of the sled
    public Vector2 spawnRange = new Vector2(12f, 8f); // Max X/Y offset from the sled
    public float lifetime = 15f;         // Seconds before auto-destroy

    float timer;

    void Update()
    {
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
            spawnDistance
        );

        Vector3 position = sled.position + offset;

        // Rotated to face the sled (they come towards you)
        Quaternion rotation = Quaternion.LookRotation(-Vector3.forward);
        GameObject grinch = Instantiate(grinchPrefab, position, rotation);

        GrinchEnemy enemy = grinch.GetComponent<GrinchEnemy>();
        if (enemy != null) enemy.target = sled;

        Destroy(grinch, lifetime);
        Destroy(grinch, lifetime); // Cleanup so they don't pile up
    }
}