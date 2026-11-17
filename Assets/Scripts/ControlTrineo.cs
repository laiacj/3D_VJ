using UnityEngine;

public class ControlTrineo : MonoBehaviour
{
    public float velocidad = 5f;
    public float giro = 90f;

    void Update()
    {
        float avance = Input.GetAxis("Vertical");
        float rotar = Input.GetAxis("Horizontal");

        transform.Translate(Vector3.forward * avance * velocidad * Time.deltaTime);
        transform.Rotate(0f, rotar * giro * Time.deltaTime, 0f);
    }
}
