using UnityEngine;

public class LaserPowerUp : MonoBehaviour
{
    [Header("Movement & Visuals")]
    public float bobAmplitude = 0.35f;
    public float bobFrequency = 3f;
    public float autoDestroyTime = 20f;
    public float pickupMargin = 2.0f;

    Vector3 startPos;
    Camera mainCam;
    Collider sledCollider;
    Transform sledTransform;
    SledWeapons weapons;
    bool collected;

    void Start()
    {
        startPos = transform.position;
        mainCam = Camera.main;

        SledController controller = FindObjectOfType<SledController>();
        if (controller != null)
        {
            sledTransform = controller.transform;
            sledCollider = controller.GetComponent<Collider>();
        }

        weapons = FindObjectOfType<SledWeapons>();
        Destroy(transform.root.gameObject, autoDestroyTime);
    }

    void Update()
    {
        float newY = startPos.y + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.position = new Vector3(startPos.x, newY, startPos.z);

        if (mainCam != null)
            transform.rotation = mainCam.transform.rotation;

        if (sledCollider != null)
        {
            // Mide la distancia desde el power-up hasta el borde más cercano del BoxCollider del trineo
            Vector3 closest = sledCollider.ClosestPoint(transform.position);
            if (Vector3.Distance(transform.position, closest) <= pickupMargin)
                Collect();
        }
        else if (sledTransform != null && Vector3.Distance(transform.position, sledTransform.position) <= pickupMargin + 2f)
        {
            Collect();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<SledController>() != null)
            Collect();
    }

    void Collect()
    {
        if (collected) return;
        collected = true;

        if (weapons != null)
            weapons.ActivateLaserBoost();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPowerUp();

        Destroy(transform.root.gameObject);
    }
}