using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public float invulnerabilityTime = 1f;
    public CheckpointManager checkpointManager;

    [Header("Lives")]
    public int maxLives = 3;
    public float respawnInvulnerability = 2f;   // Grace period after losing a life
    public float respawnDelay = 1f;             // Seconds to wait before respawning / Game Over
    public bool drawDebugLabel = false;         // Old OnGUI text; the HUD replaces it

    [Header("Death Effects")]
    public GameObject deathEffectPrefab;
    public bool hideSledWhileDead = true;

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
    bool isRespawning;
    Vector3 posicionInicial;
    SledController sled;
    SledWeapons weapons;
    readonly List<Renderer> hiddenRenderers = new List<Renderer>();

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
        if (IsGameOver || isRespawning || invulnerable || HasShield) return;
        if (Time.time < lastHitTime + invulnerabilityTime) return;
        if (Time.time < respawnShieldUntil) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        Debug.Log("Health: " + currentHealth);

        if (currentHealth <= 0)
            StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        isRespawning = true;
        lives = Mathf.Max(0, lives - 1);

        if (weapons != null)
            weapons.ResetLaserBoost();

        shieldTimer = 0f;
        if (shieldVisual != null)
            shieldVisual.SetActive(false);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPlayerDeath();

        if (deathEffectPrefab != null)
        {
            GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        bool sledWasEnabled = sled != null && sled.enabled;
        bool weaponsWasEnabled = weapons != null && weapons.enabled;

        if (sled != null) sled.enabled = false;
        if (weapons != null) weapons.enabled = false;
        if (hideSledWhileDead) SetSledVisible(false);

        yield return new WaitForSeconds(respawnDelay);

        if (lives <= 0)
        {
            IsGameOver = true;
            isRespawning = false;
            SceneManager.LoadScene("GameOver");
            yield break;
        }

        Respawn();

        if (hideSledWhileDead) SetSledVisible(true);
        if (sled != null) sled.enabled = sledWasEnabled;
        if (weapons != null) weapons.enabled = weaponsWasEnabled;

        respawnShieldUntil = Time.time + respawnInvulnerability;
        isRespawning = false;
    }

    void SetSledVisible(bool visible)
    {
        if (!visible)
        {
            hiddenRenderers.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(false))
            {
                if (r.enabled)
                {
                    r.enabled = false;
                    hiddenRenderers.Add(r);
                }
            }
        }
        else
        {
            foreach (Renderer r in hiddenRenderers)
            {
                if (r != null) r.enabled = true;
            }
            hiddenRenderers.Clear();
        }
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
        if (IsGameOver || isRespawning || amount <= 0) return;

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
        if (IsGameOver || isRespawning) return;

        shieldTimer = duration;
        if (shieldVisual != null)
            shieldVisual.SetActive(true);

        Debug.Log($"¡Escudo activado durante {duration} segundos!");
    }
}