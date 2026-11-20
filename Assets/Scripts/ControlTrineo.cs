using UnityEngine;

public class ControlTrineo : MonoBehaviour
{
    public float velocidad = 5f;
    public float velocidadVertical = 3f;
    public float giro = 90f;
    public float alturaMinima = 0f;

    void Update()
    {
        float avance = Input.GetAxis("Vertical");
        float rotar = Input.GetAxis("Horizontal");

        float vertical = 0f;
        if (Input.GetKey(KeyCode.Q)) vertical = 1f;
        if (Input.GetKey(KeyCode.E)) vertical = -1f;

        transform.Translate(Vector3.forward * avance * velocidad * Time.deltaTime);
        transform.Translate(Vector3.up * vertical * velocidadVertical * Time.deltaTime, Space.World);
        transform.Rotate(0f, rotar * giro * Time.deltaTime, 0f);

        Vector3 pos = transform.position;
        pos.y = Mathf.Max(pos.y, alturaMinima);
        transform.position = pos;
    }
}