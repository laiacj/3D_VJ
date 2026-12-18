using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [HideInInspector] public CheckpointManager manager;
    [HideInInspector] public int indice;

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Algo entró en el aro " + indice + ": " + other.name);

        if (other.GetComponentInParent<SledController>() != null)
        {
            if (manager != null)
                manager.Pasado(this);
            else
                Debug.LogError("El aro " + indice + " no tiene asignado el CheckpointManager.");
        }
    }
}