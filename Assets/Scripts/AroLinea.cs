using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(LineRenderer))]
public class AroLinea : MonoBehaviour
{
    public float radio = 5f;
    public int puntos = 40;

    void OnEnable()
    {
        var lr = GetComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = puntos;
        for (int i = 0; i < puntos; i++)
        {
            float a = i * Mathf.PI * 2f / puntos;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radio, Mathf.Sin(a) * radio, 0f));
        }
    }
}
