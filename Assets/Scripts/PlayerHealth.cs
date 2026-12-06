using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public float invulnerabilityTime = 1f;
    public CheckpointManager checkpointManager;

    public int currentHealth;

    float lastHitTime = -999f;
    Vector3 posicionInicial;
    SledController sled;
    [HideInInspector] public bool invulnerable;   // Set by the barrel roll shield

    void Start()
    {
        currentHealth = maxHealth;
        sled = GetComponent<SledController>();

        // Incluye startHeight si SledController está en el trineo
        posicionInicial = transform.position;
        if (sled != null)
            posicionInicial.y += sled.startHeight;

        if (checkpointManager == null)
            checkpointManager = FindObjectOfType<CheckpointManager>();
    }

    public void TakeDamage(int amount)
    {
        if (invulnerable) return;
        if (Time.time < lastHitTime + invulnerabilityTime) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        Debug.Log("Health: " + currentHealth);

        if (currentHealth <= 0)
            Respawn();
    }

    void Respawn()
    {
        currentHealth = maxHealth;
        lastHitTime = Time.time;

        Transform ultimo = checkpointManager != null ? checkpointManager.GetUltimoCheckpoint() : null;
        Vector3 destino = ultimo != null ? ultimo.position : posicionInicial;

        if (sled != null)
            sled.Teleport(destino);
        else
            transform.position = destino;

        Physics.SyncTransforms();
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 200, 30), "Health: " + currentHealth);
    }
}