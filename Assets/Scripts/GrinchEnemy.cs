using UnityEngine;

public class GrinchEnemy : MonoBehaviour
{
    enum State { Hovering, Chasing }

    [Header("Death")]
    public GameObject explosionPrefab;

    [Header("Hover")]
    public float hoverTime = 3f;        // Seconds floating before attacking
    public float bobAmplitude = 0.5f;   // Up/down floating range
    public float bobSpeed = 2f;

    [Header("Chase")]
    public float chaseSpeed = 12f;
    public float turnSpeed = 3f;        // How fast it turns to face the sled

    [Header("Attack")]
    public int damage = 10;

    [HideInInspector] public Transform target; // Set by the spawner

    State state = State.Hovering;
    float timer;
    Vector3 startPos;
    float bobPhase;

    void Start()
    {
        startPos = transform.position;
        bobPhase = Random.value * Mathf.PI * 2f; // So they don't all bob in sync
    }

    void Update()
    {
        if (target == null) return;

        switch (state)
        {
            case State.Hovering:
                Hover();
                break;
            case State.Chasing:
                Chase();
                break;
        }
    }

    void Hover()
    {
        float bob = Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobAmplitude;
        transform.position = startPos + Vector3.up * bob;
        FaceTarget();

        timer += Time.deltaTime;
        if (timer >= hoverTime)
            state = State.Chasing;
    }

    void Chase()
    {
        transform.position = Vector3.MoveTowards(
            transform.position, target.position, chaseSpeed * Time.deltaTime);
        FaceTarget();
    }

    void FaceTarget()
    {
        Vector3 dir = target.position - transform.position;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        Hit(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        Hit(collision.collider);
    }

    void Hit(Collider other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        health.TakeDamage(damage);

        if (explosionPrefab != null)
        {
            // Spawn at the Grinch's position, but as a child of the sled so it follows it
            GameObject fx = Instantiate(
                explosionPrefab,
                transform.position,
                Quaternion.identity,
                health.transform);   // parent = sled

            Destroy(fx, 3f);
        }

        Destroy(gameObject);
    }
}