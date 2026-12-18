using UnityEngine;

public class CameraLookAt : MonoBehaviour
{
    [Header("Objetivo a mirar")]
    public Transform target;                    // Arrastra aquí a Santa
    public Vector3 offset = new Vector3(0f, 1.5f, 0f); // Ajuste para apuntar al torso/cara y no a los pies

    [Header("Suavizado (opcional)")]
    public bool smoothLook = false;
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 lookPosition = target.position + offset;

        if (!smoothLook)
        {
            // Mira directamente al instante
            transform.LookAt(lookPosition);
        }
        else
        {
            // Gira suavemente hacia Santa
            Vector3 direction = lookPosition - transform.position;
            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, smoothSpeed * Time.deltaTime);
            }
        }
    }
}
