using UnityEngine;

public class ControlTrineo : MonoBehaviour
{
    public float velocidad = 5f;
    public float velocidadVertical = 3f;
    public float giro = 90f;

    Rigidbody rb;
    float avance, rotar, vertical;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        avance = Input.GetAxis("Vertical");
        rotar = Input.GetAxis("Horizontal");

        vertical = 0f;
        if (Input.GetKey(KeyCode.Q)) vertical = 1f;
        if (Input.GetKey(KeyCode.E)) vertical = -1f;
    }

    void FixedUpdate()
    {
        rb.velocity = transform.forward * avance * velocidad
                    + Vector3.up * vertical * velocidadVertical;
        rb.angularVelocity = Vector3.up * rotar * giro * Mathf.Deg2Rad;
    }
}