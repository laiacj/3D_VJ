using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    Checkpoint[] checkpoints;
    int siguiente = 0;

    void Start()
    {
        checkpoints = GetComponentsInChildren<Checkpoint>(true);
        for (int i = 0; i < checkpoints.Length; i++)
        {
            checkpoints[i].manager = this;
            checkpoints[i].indice = i;
        }
        Mostrar();
    }

    public void Pasado(Checkpoint c)
    {
        if (c.indice != siguiente) return;
        siguiente++;
        Debug.Log("Checkpoint " + siguiente + " de " + checkpoints.Length);
        if (siguiente >= checkpoints.Length) Debug.Log("Circuito completado");
        Mostrar();
    }

    void Mostrar()
    {
        for (int i = 0; i < checkpoints.Length; i++)
            checkpoints[i].gameObject.SetActive(i == siguiente);
    }

    public Transform GetUltimoCheckpoint()
    {
        if (siguiente > 0 && checkpoints != null && siguiente - 1 < checkpoints.Length)
        {
            return checkpoints[siguiente - 1].transform;
        }
        return null;
    }
}