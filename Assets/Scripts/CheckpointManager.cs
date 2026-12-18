using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    [Header("Audio (optional)")]
    public AudioClip checkpointSfx;
    public AudioClip finalCheckpointSfx; // Opcional: si lo dejas vacío, suena checkpointSfx
    [Range(0f, 1f)] public float checkpointVolume = 1f;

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

        if (siguiente >= checkpoints.Length)
        {
            Debug.Log("Circuito completado");
            if (AudioManager.Instance != null)
            {
                AudioClip clip = finalCheckpointSfx != null ? finalCheckpointSfx : checkpointSfx;
                if (clip != null)
                    AudioManager.Instance.PlaySFX(clip, checkpointVolume);
            }
        }
        else if (checkpointSfx != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(checkpointSfx, checkpointVolume);
        }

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