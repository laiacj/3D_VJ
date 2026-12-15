using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Health")]
    public Image healthFill;            // Filled, Horizontal
    public Image healthTrail;           // Optional
    public float fillSpeed = 2f;
    public float trailSpeed = 0.3f;

    [Header("Lives")]
    public Image[] lifeIcons;
    public Sprite lifeFull;
    public Sprite lifeLost;

    [Header("Bombs")]
    public Image bombIconFill;          // Coloured icon on top. Filled, Radial 360
    public TMP_Text bombCountText;
    public bool showMaxBombs = true;    // "8/12" instead of "8"
    public Color emptyColor = new Color(1f, 0.3f, 0.3f);

    [Header("Laser heat")]
    public Image laserFill;             // Filled, Horizontal, Origin Left
    public TMP_Text laserLevelText;     // Arrastra aquí LaserLevelText
    public Color laserNormalColor = new Color(0.3f, 0.9f, 1f);
    public Color laserHotColor = new Color(1f, 0.6f, 0.1f);
    public Color laserOverheatColor = new Color(1f, 0.15f, 0.15f);
    public Color laserProTextColor = new Color(1f, 0.85f, 0.1f); // Dorado brillante para PRO
    public float blinkSpeed = 12f;

    [Header("Barrel roll")]
    public Image rollIconFill;          // Coloured icon on top. Filled, Radial 360
    public Image rollIcon;              // Object that does the little "pop"

    [Header("Damage flash")]
    public Image damageFlash;
    public float flashStrength = 0.45f;
    public float flashFade = 2.5f;

    [Header("Game over")]
    public GameObject gameOverPanel;

    PlayerHealth health;
    SledController sled;
    SledWeapons weapons;

    int lastHealth, lastLives;
    float flash, pulse, laserPop;
    bool laserWasPro = false;
    bool rollWasReady = true;
    Color bombTextColor = Color.white;

    void Start()
    {
        if (bombCountText != null) bombTextColor = bombCountText.color;
        if (damageFlash != null) damageFlash.raycastTarget = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (bombIconFill != null) bombIconFill.fillAmount = 1f;
        if (rollIconFill != null) rollIconFill.fillAmount = 1f;
    }

    void FindPlayer()
    {
        health = FindObjectOfType<PlayerHealth>();
        if (health == null) return;

        sled = health.GetComponent<SledController>();
        weapons = FindObjectOfType<SledWeapons>();

        lastHealth = health.maxHealth;
        lastLives = health.maxLives;
    }

    void Update()
    {
        if (health == null) { FindPlayer(); return; }
        if (health.lives == 0 && !health.IsGameOver) return;

        UpdateHealth();
        UpdateLives();
        UpdateBombs();
        UpdateLaser();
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
        if (lifeIcons == null) return;

        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (lifeIcons[i] == null) continue;
            lifeIcons[i].sprite = lifeFull;
            lifeIcons[i].enabled = i < health.lives;   // Hidden when lost
        }
    }

    void UpdateBombs()
    {
        if (weapons == null) return;

        // 1 = ready, 0 = just fired. With no bombs left it stays empty
        if (bombIconFill != null)
            bombIconFill.fillAmount = weapons.bombsLeft <= 0 ? 0f : 1f - weapons.BombCooldown01;

        if (bombCountText != null)
        {
            bombCountText.text = showMaxBombs
                ? weapons.bombsLeft + "/" + weapons.maxBombs
                : weapons.bombsLeft.ToString();
            bombCountText.color = weapons.bombsLeft == 0 ? emptyColor : bombTextColor;
        }
    }

    void UpdateLaser()
    {
        if (weapons == null) return;

        if (laserFill != null)
        {
            float h = weapons.Heat01;
            laserFill.fillAmount = 1f - h;   // Full = ready, empty = overheated

            Color c = Color.Lerp(laserNormalColor, laserHotColor, h);
            if (weapons.IsOverheated)
            {
                float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * blinkSpeed);
                c = Color.Lerp(laserOverheatColor, Color.white, blink * 0.35f);
            }
            laserFill.color = c;
        }

        if (laserLevelText != null)
        {
            bool isPro = weapons.HasLaserBoost;

            // Detecta el instante en que pasas de NORMAL a PRO para hacer el pop
            if (isPro && !laserWasPro)
                laserPop = 1f;
            laserWasPro = isPro;

            laserPop = Mathf.MoveTowards(laserPop, 0f, 3.5f * Time.deltaTime);

            laserLevelText.text = isPro ? "PRO" : "NORMAL";
            laserLevelText.color = isPro ? laserProTextColor : new Color(0.85f, 0.85f, 0.85f, 0.8f);
            laserLevelText.fontStyle = isPro ? FontStyles.Bold | FontStyles.Italic : FontStyles.Normal;

            float baseScale = isPro ? 1.15f : 0.95f;
            laserLevelText.rectTransform.localScale = Vector3.one * (baseScale + 0.35f * laserPop);
        }
    }

    void UpdateRoll()
    {
        if (sled == null) return;

        float cd = sled.RollCooldown01;
        bool ready = cd <= 0f;

        if (rollIconFill != null) rollIconFill.fillAmount = 1f - cd;

        if (ready && !rollWasReady) pulse = 1f;   // Little pop when it becomes available
        rollWasReady = ready;
        pulse = Mathf.MoveTowards(pulse, 0f, 4f * Time.deltaTime);

        if (rollIcon != null)
            rollIcon.rectTransform.localScale = Vector3.one * (1f + 0.25f * pulse);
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