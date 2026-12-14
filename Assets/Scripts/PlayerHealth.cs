using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public float invulnerabilityTime = 1f;
    public CheckpointManager checkpointManager;

    [Header("Lives")]
    public int maxLives = 3;
    public float respawnInvulnerability = 2f;   // Grace period after losing a life
    public bool drawDebugLabel = false;         // Old OnGUI text; the HUD replaces it

    public int currentHealth;
    public int lives;

    [Header("Power-Up Shield")]
    public GameObject shieldVisual;

    float shieldTimer;
    public bool HasShield => shieldTimer > 0f;
    public float ShieldTimeRemaining => Mathf.Max(0f, shieldTimer);

    [HideInInspector] public bool invulnerable;   // Set by the barrel roll shield

    public bool IsGameOver { get; private set; }

    float lastHitTime = -999f;
    float respawnShieldUntil;
    Vector3 posicionInicial;
    SledController sled;
    SledWeapons weapons;

    void Start()
    {
        if (shieldVisual != null)
            shieldVisual.SetActive(false);

        currentHealth = maxHealth;
        lives = maxLives;
        sled = GetComponent<SledController>();

        weapons = GetComponent<SledWeapons>();
        if (weapons == null) weapons = FindObjectOfType<SledWeapons>();

        // Incluye startHeight si SledController está en el trineo
        posicionInicial = transform.position;
        if (sled != null)
            posicionInicial.y += sled.startHeight;

        if (checkpointManager == null)
            checkpointManager = FindObjectOfType<CheckpointManager>();
    }

    public void TakeDamage(int amount)
    {
        if (IsGameOver || invulnerable || HasShield) return;
        if (Time.time < lastHitTime + invulnerabilityTime) return;
        if (Time.time < respawnShieldUntil) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        Debug.Log("Health: " + currentHealth);

        if (currentHealth <= 0)
            LoseLife();
    }

    void LoseLife()
    {
        lives--;

        if (weapons != null)
            weapons.ResetLaserBoost();

        shieldTimer = 0f;
        if (shieldVisual != null)
            shieldVisual.SetActive(false);

        if (lives <= 0)
        {
            lives = 0;
            IsGameOver = true;
            return;
        }

        Respawn();
        respawnShieldUntil = Time.time + respawnInvulnerability;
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
        if (!drawDebugLabel) return;
        GUI.Label(new Rect(10, 10, 200, 30), "Health: " + currentHealth);
    }

    public void Heal(int amount)
    {
        if (IsGameOver || amount <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        Debug.Log($"Supply Ring recogido: +{amount} HP -> Health: {currentHealth}/{maxHealth}");
    }

    void Update()
    {
        if (shieldTimer > 0f)
        {
            shieldTimer -= Time.deltaTime;

            if (shieldVisual != null)
            {
                if (shieldTimer <= 0f)
                {
                    shieldVisual.SetActive(false);
                }
                else if (shieldTimer <= 2f)
                {
                    // Parpadeo rápido los últimos 2 segundos para avisar
                    bool visible = Mathf.FloorToInt(shieldTimer * 10f) % 2 == 0;
                    shieldVisual.SetActive(visible);
                }
                else if (!shieldVisual.activeSelf)
                {
                    shieldVisual.SetActive(true);
                }
            }

            if (shieldTimer <= 0f)
            {
                shieldTimer = 0f;
                Debug.Log("Escudo terminado.");
            }
        }
    }

    public void ActivateShield(float duration)
    {
        shieldTimer = duration;
        if (shieldVisual != null)
            shieldVisual.SetActive(true);

        Debug.Log($"¡Escudo activado durante {duration} segundos!");
    }
}