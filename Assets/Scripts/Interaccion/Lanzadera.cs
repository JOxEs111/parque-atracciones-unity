using System.Collections;
using UnityEngine;

public class Lanzadera : Interactuable
{
    [Header("Referencias")]
    [Tooltip("Objeto hijo que representa la góndola que sube y baja")]
    public Transform gondola;

    [Header("Movimiento (63 m según esquema)")]
    public float alturaMaxima = 63f;
    public float velocidadSubida = 12f;
    public float tiempoArriba = 2f;
    public float velocidadCaida = 35f;

    private Vector3 posicionInicial;

    void Start()
    {
        if (gondola != null)
            posicionInicial = gondola.localPosition;
    }

    protected override IEnumerator Secuencia()
    {
        if (gondola != null)
        {
            Vector3 posicionArriba = posicionInicial + Vector3.up * alturaMaxima;

            // 1. Subida
            while (Vector3.Distance(gondola.localPosition, posicionArriba) > 0.05f)
            {
                gondola.localPosition = Vector3.MoveTowards(
                    gondola.localPosition, posicionArriba, velocidadSubida * Time.deltaTime);
                yield return null;
            }

            // 2. Pausa arriba
            yield return new WaitForSeconds(tiempoArriba);

            // 3. Caída
            while (Vector3.Distance(gondola.localPosition, posicionInicial) > 0.05f)
            {
                gondola.localPosition = Vector3.MoveTowards(
                    gondola.localPosition, posicionInicial, velocidadCaida * Time.deltaTime);
                yield return null;
            }

            gondola.localPosition = posicionInicial;
        }
    }
}
