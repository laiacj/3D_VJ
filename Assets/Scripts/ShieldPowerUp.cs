using UnityEngine;

public class ShieldPowerUp : MonoBehaviour
{
    [Header("Shield Settings")]
    public float shieldDuration = 10f;      // 10 segundos de protección al cogerlo

    [Header("180 Spin & Hover Intro")]
    public float hoverDuration = 0.5f;      // Tiempo que flota delante girando 180°
    public float spinDuration = 0.45f;      // Duración de la vuelta de 180°
    public float spawnDistanceAhead = 12f;  // Distancia delante del trineo para que se vea bien
    public float hoverRise = 0.8f;

    [Header("Magnet Pull")]
    public float pullDuration = 0.35f;      // Tiempo que tarda en volar hacia el trineo

    float age;
    Vector3 startSledOffset;
    Camera mainCam;
    SledController sledController;
    Transform sledTransform;
    PlayerHealth playerHealth;
    bool collected;

    void Start()
    {
        mainCam = Camera.main;
        sledController = FindObjectOfType<SledController>();
        if (sledController != null)
            sledTransform = sledController.transform;

        playerHealth = FindObjectOfType<PlayerHealth>();

        // Guardamos el desplazamiento X/Y inicial respecto al trineo, con Z fija por delante
        if (sledTransform != null)
        {
            startSledOffset = new Vector3(
                transform.position.x - sledTransform.position.x,
                transform.position.y - sledTransform.position.y,
                spawnDistanceAhead
            );
        }

        Destroy(transform.root.gameObject, hoverDuration + pullDuration + 1f);
    }

    void LateUpdate()
    {
        age += Time.deltaTime;

        // 1. Mira siempre a la cámara + giro inicial de 180° que frena y queda de frente
        Quaternion baseRot = mainCam != null ? mainCam.transform.rotation : Quaternion.identity;
        float tSpin = Mathf.Clamp01(age / spinDuration);
        float easedSpin = 1f - Mathf.Pow(1f - tSpin, 3f);
        float extraYaw = Mathf.Lerp(180f, 0f, easedSpin);
        transform.rotation = baseRot * Quaternion.Euler(0f, extraYaw, 0f);

        if (sledTransform == null) return;

        // 2. Fase de presentación: avanza en todo momento con el trineo a 12m por delante mientras gira 180°
        if (age < hoverDuration)
        {
            float tHover = Mathf.Clamp01(age / hoverDuration);
            float easedHover = 1f - Mathf.Pow(1f - tHover, 2f);
            Vector3 hoverOffset = startSledOffset + Vector3.up * (hoverRise * easedHover);

            transform.position = sledTransform.position + hoverOffset;
            return;
        }

        // 3. Fase imán: reduce el offset relativo a (0,0,0) mientras sigue avanzando con el trineo
        float tPull = Mathf.Clamp01((age - hoverDuration) / pullDuration);
        float easedPull = tPull * tPull; // EaseInQuad: arranca suave y acelera hacia el trineo
        Vector3 peakOffset = startSledOffset + Vector3.up * hoverRise;
        Vector3 currentOffset = Vector3.Lerp(peakOffset, Vector3.zero, easedPull);

        transform.position = sledTransform.position + currentOffset;

        if (tPull >= 1f)
            Collect();
    }

    void Collect()
    {
        if (collected) return;
        collected = true;

        if (playerHealth != null)
            playerHealth.ActivateShield(shieldDuration);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPowerUp();

        Destroy(transform.root.gameObject);
    }
}