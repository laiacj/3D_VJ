using UnityEngine;

public class AvionCruce : MonoBehaviour
{
    [Header("Referencias")]
    public SledController trineo;          // Arrastra Sleigh_Christmas aquí en el Inspector

    [Header("Velocidades y distancias")]
    public float velocidadAvion = 12f;
    public float distanciaLateral = 50f;
    public float alturaExtra = 0f;
    public bool izquierdaADerecha = true;

    float zCruce;
    float distanciaDisparoZ;
    float direccion;
    bool enMarcha = false;
    bool completado = false;

    void Start()
    {
        if (trineo == null)
            trineo = FindObjectOfType<SledController>();

        if (trineo == null)
        {
            Debug.LogError("AvionCruce: Falta asignar Sleigh_Christmas en el Inspector.");
            return;
        }

        zCruce = transform.position.z;
        direccion = izquierdaADerecha ? 1f : -1f;

        float tiempoHastaCentro = distanciaLateral / velocidadAvion;
        distanciaDisparoZ = trineo.forwardSpeed * tiempoHastaCentro;

        Debug.Log("Avión configurado. Z avión=" + zCruce + " | Z trineo inicial=" + trineo.transform.position.z + " | Disparará a " + distanciaDisparoZ + "m");
    }

    void Update()
    {
        if (trineo == null || completado) return;

        float distanciaActualZ = zCruce - trineo.transform.position.z;

        if (!enMarcha && distanciaActualZ <= distanciaDisparoZ && distanciaActualZ > -30f)
        {
            enMarcha = true;
            float railX = trineo.transform.position.x - trineo.Offset.x;
            float railY = trineo.transform.position.y - trineo.Offset.y;

            transform.position = new Vector3(
                railX - (direccion * distanciaLateral),
                railY + alturaExtra,
                zCruce
            );
            transform.rotation = Quaternion.LookRotation(new Vector3(direccion, 0f, 0f));

            Debug.Log("¡AVIÓN EN MARCHA! Saliendo desde: " + transform.position);
        }

        if (enMarcha)
        {
            transform.position += new Vector3(direccion * velocidadAvion * Time.deltaTime, 0f, 0f);

            float centroX = trineo.transform.position.x - trineo.Offset.x;
            if (Mathf.Abs(transform.position.x - centroX) > distanciaLateral + 60f)
            {
                completado = true;
            }
        }
    }
}