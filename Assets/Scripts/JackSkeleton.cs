using UnityEngine;

public class JackEnemy : MonoBehaviour
{
    [Header("Chase")]
    public float chaseSpeed = 22f;      // Keep it above the sled's forwardSpeed
    public float acceleration = 10f;
    public float turnSpeed = 2.5f;      // Lower = wider curves, easier to dodge

    [Header("Attack")]
    public int damage = 10;
    public GameObject explosionPrefab;

    [Header("Life")]
    public float lifetime = 15f;

    [HideInInspector] public Transform target; // Set by the spawner

    float currentSpeed;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (target == null) return;

        currentSpeed = Mathf.MoveTowards(currentSpeed, chaseSpeed, acceleration * Time.deltaTime);

        Vector3 dir = target.position - transform.position;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }

        transform.position += transform.forward * currentSpeed * Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        health.TakeDamage(damage);

        if (explosionPrefab != null)
        {
            GameObject fx = Instantiate(explosionPrefab, transform.position,
                                        Quaternion.identity, health.transform);
            Destroy(fx, 3f);
        }

        Destroy(gameObject);
    }
}