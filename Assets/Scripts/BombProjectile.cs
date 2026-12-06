using System.Collections.Generic;
using UnityEngine;

public class BombProjectile : MonoBehaviour
{
    public float lifetime = 6f;
    public float spinSpeed = 240f;

    [HideInInspector] public Transform owner;          // The sled, so it doesn't explode on it
    [HideInInspector] public GameObject explosionPrefab;
    [HideInInspector] public float radius = 6f;
    [HideInInspector] public int damage = 40;

    Vector3 velocity;
    Vector3 targetPoint;
    bool exploded;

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

    public void Launch(Vector3 vel, Vector3 target)
    {
        velocity = vel;
        targetPoint = target;
    }

    void Update()
    {
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(Vector3.one * spinSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (owner != null && other.transform.IsChildOf(owner)) return;
        if (other.GetComponentInParent<BombProjectile>() != null) return;
        if (other.GetComponentInParent<GiftProjectile>() != null) return; // Jack's gifts

        Explode();
    }

    void Explode()
    {
        if (exploded) return;
        exploded = true;

        // Area damage (each enemy only once)
        HashSet<IDamageable> hit = new HashSet<IDamageable>();
        Collider[] cols = Physics.OverlapSphere(transform.position, radius, ~0,
                                                QueryTriggerInteraction.Collide);
        foreach (Collider c in cols)
        {
            IDamageable d = c.GetComponentInParent<IDamageable>();
            if (d != null && hit.Add(d)) d.TakeHit(damage);
        }

        if (explosionPrefab != null)
        {
            GameObject fx = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        Destroy(gameObject);
    }
}