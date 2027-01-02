using System.Collections;
using UnityEngine;

/// <summary>
/// Los surtidores suben, aguantan y bajan. Cada chorro tiene el pivote en su base, así que se anima su escala en Y.
/// </summary>
public class Fuente : Interactuable
{
    [Header("Surtidores (hijos Chorro de I4 e I5)")]
    public Transform[] chorros = new Transform[0];

    [Header("Tiempos")]
    public float duracion = 10f; // en total, contando la subida y la bajada
    public float tiempoRampa = 1f;

    void Awake()
    {
        Mostrar(0f);
    }

    protected override IEnumerator Secuencia()
    {
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            Mostrar(Mathf.Clamp01(Mathf.Min(t, duracion - t) / tiempoRampa));
            yield return null;
        }

        Mostrar(0f);
    }

    void Mostrar(float altura)
    {
        foreach (var chorro in chorros)
        {
            chorro.gameObject.SetActive(altura > 0f);
            chorro.localScale = new Vector3(1f, altura, 1f);
        }
    }
}
