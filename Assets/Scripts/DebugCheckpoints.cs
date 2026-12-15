using UnityEngine;

public class DebugCheckpoints : MonoBehaviour
{
    [Header("Referencias")]
    public SledController sled;
    public Transform startPoint;       // Punto 0: inicio del juego (si lo dejas vacío, guarda la posición inicial automática)
    public Transform checkpoint1;      // Punto 1: primer checkpoint
    public Transform checkpoint2;      // Punto 2: segundo checkpoint
    public Transform checkpoint3;   // Punto 3: tercer checkpoint 

    Vector3 initialPos;

    void Start()
    {
        if (sled == null)
            sled = FindObjectOfType<SledController>();

        if (startPoint != null)
        {
            initialPos = startPoint.position;
        }
        else if (sled != null)
        {
            // Misma lógica que PlayerHealth.Start() para respetar startHeight
            initialPos = sled.transform.position;
            initialPos.y += sled.startHeight;
        }
    }

    void Update()
    {
        if (sled == null) return;

        // 0: Inicio del juego (acepta tanto el 0 de arriba del teclado como el del teclado numérico)
        if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
        {
            TeleportTo(initialPos, "Inicio (0)");
        }
        // 1: Primer checkpoint
        else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            if (checkpoint1 != null)
                TeleportTo(checkpoint1.position, "Checkpoint 1");
        }
        // 2: Segundo checkpoint
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            if (checkpoint2 != null)
                TeleportTo(checkpoint2.position, "Checkpoint 2");
        }
        
        // 3: Tercer checkpoint (descomenta este bloque y la variable de arriba cuando lo crees)
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
        {
            if (checkpoint3 != null)
                TeleportTo(checkpoint3.position, "Checkpoint 3");
        }
        
    }

    void TeleportTo(Vector3 destino, string nombre)
    {
        // Solo mueve el trineo: no toca vidas, salud, láser PRO ni escudo
        sled.Teleport(destino);
        Physics.SyncTransforms();
        Debug.Log("Teletransportado a: " + nombre);
    }
}