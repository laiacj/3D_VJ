using UnityEngine;

public class GiftProjectile : MonoBehaviour
{
    public float lifetime = 8f;
    public float spinSpeed = 180f;
    [HideInInspector] public GameObject hitEffectPrefab;

    Vector3 velocity;
    int damage;
    bool hasHit;

    void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        Collider c = GetComponentInChildren<Collider>();
        if (c == null) c = gameObject.AddComponent<SphereCollider>();
        c.isTrigger = true;

        Destroy(gameObject, lifetime);
    }

    public void Launch(Vector3 vel, int dmg)
    {
        velocity = vel;
        damage = dmg;
    }

    void Update()
    {
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(Vector3.one * spinSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return; // Ignore Jack, houses, etc.

        hasHit = true;
        health.TakeDamage(damage);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        if (hitEffectPrefab != null)
        {
            GameObject fx = Instantiate(hitEffectPrefab, transform.position,
                                        Quaternion.identity, health.transform);
            Destroy(fx, 3f);
        }

        Destroy(gameObject);
    }
}