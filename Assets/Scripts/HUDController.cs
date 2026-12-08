using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Health")]
    public Image healthFill;            // Image Type: Filled, Horizontal
    public Image healthTrail;           // Optional: red bar that drains slowly
    public float fillSpeed = 2f;
    public float trailSpeed = 0.3f;

    [Header("Lives")]
    public Image[] lifeIcons;
    public Sprite lifeFull;
    public Sprite lifeLost;

    [Header("Bombs")]
    public Image bombCooldownMask;      // Filled, Radial 360
    public TMP_Text bombCountText;
    public Color emptyColor = new Color(1f, 0.3f, 0.3f);

    [Header("Barrel roll")]
    public Image rollCooldownMask;      // Filled, Radial 360
    public Image rollIcon;

    [Header("Damage flash")]
    public Image damageFlash;           // Full-screen red image, alpha 0
    public float flashStrength = 0.45f;
    public float flashFade = 2.5f;

    [Header("Game over")]
    public GameObject gameOverPanel;

    PlayerHealth health;
    SledController sled;
    SledWeapons weapons;

    int lastHealth, lastLives;
    float flash, pulse;
    bool rollWasReady = true;
    Color bombTextColor = Color.white;

    void Start()
    {
        if (bombCountText != null) bombTextColor = bombCountText.color;
        if (damageFlash != null) damageFlash.raycastTarget = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    void FindPlayer()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p == null) return;

        health = p.GetComponent<PlayerHealth>();
        sled = p.GetComponent<SledController>();
        weapons = FindObjectOfType<SledWeapons>();
        if (health != null)
        {
            lastHealth = health.maxHealth;
            lastLives = health.maxLives;
        }
    }

    void Update()
    {
        if (health == null) { FindPlayer(); return; }
        if (health.lives == 0 && !health.IsGameOver) return; // PlayerHealth hasn't started yet

        UpdateHealth();
        UpdateLives();
        UpdateBombs();
        UpdateRoll();
        UpdateFlash();
        UpdateGameOver();

        lastHealth = health.currentHealth;
        lastLives = health.lives;
    }

    void UpdateHealth()
    {
        if (healthFill == null) return;

        float target = (float)health.currentHealth / health.maxHealth;
        healthFill.fillAmount = Mathf.MoveTowards(healthFill.fillAmount, target, fillSpeed * Time.deltaTime);

        if (healthTrail != null)
        {
            float t = Mathf.MoveTowards(healthTrail.fillAmount, healthFill.fillAmount, trailSpeed * Time.deltaTime);
            healthTrail.fillAmount = Mathf.Max(healthFill.fillAmount, t);
        }
    }

    void UpdateLives()
    {
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (lifeIcons[i] == null) continue;
            lifeIcons[i].sprite = i < health.lives ? lifeFull : lifeLost;
        }
    }

    void UpdateBombs()
    {
        if (weapons == null) return;

        if (bombCooldownMask != null) bombCooldownMask.fillAmount = weapons.BombCooldown01;
        if (bombCountText != null)
        {
            bombCountText.text = weapons.bombsLeft.ToString();
            bombCountText.color = weapons.bombsLeft == 0 ? emptyColor : bombTextColor;
        }
    }

    void UpdateRoll()
    {
        if (sled == null) return;

        float cd = sled.RollCooldown01;
        bool ready = cd <= 0f;

        if (rollCooldownMask != null) rollCooldownMask.fillAmount = cd;

        if (ready && !rollWasReady) pulse = 1f;   // Little pop when it becomes available
        rollWasReady = ready;
        pulse = Mathf.MoveTowards(pulse, 0f, 4f * Time.deltaTime);

        if (rollIcon != null)
        {
            rollIcon.rectTransform.localScale = Vector3.one * (1f + 0.25f * pulse);
            rollIcon.color = ready ? Color.white : new Color(1f, 1f, 1f, 0.6f);
        }
    }

    void UpdateFlash()
    {
        if (damageFlash == null) return;

        if (health.currentHealth < lastHealth || health.lives < lastLives)
            flash = flashStrength;

        flash = Mathf.MoveTowards(flash, 0f, flashFade * flashStrength * Time.deltaTime);
        Color c = damageFlash.color;
        c.a = flash;
        damageFlash.color = c;
    }

    void UpdateGameOver()
    {
        if (gameOverPanel == null) return;

        gameOverPanel.SetActive(health.IsGameOver);
        if (health.IsGameOver && Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}