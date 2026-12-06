using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public float invulnerabilityTime = 1f; // Short grace period after a hit

    public int currentHealth;

    float lastHitTime = -999f;
    [HideInInspector] public bool invulnerable;   // Set by the barrel roll shield

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (invulnerable) return;
        if (Time.time < lastHitTime + invulnerabilityTime) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        Debug.Log("Health: " + currentHealth);

        if (currentHealth <= 0)
            Die();
    }

    void Die()
    {
        // Temporary: reload the scene. Replace with a Game Over screen later.
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 200, 30), "Health: " + currentHealth);
    }
}