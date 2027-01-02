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

    [Header("Caída y frenada")]
    public float gravedadCaida = 9.81f;
    public float deceleracionFreno = 25f;
    public float velocidadMinima = 0.5f; // para que termine de posarse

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

            // 3. Caída libre hasta que hace falta frenar para llegar abajo parado.
            float velocidad = 0f;
            float restante = gondola.localPosition.y - posicionInicial.y;
            while (restante > 0.01f)
            {
                float limiteFreno = Mathf.Sqrt(2f * deceleracionFreno * restante);
                velocidad = Mathf.Min(velocidad + gravedadCaida * Time.deltaTime, limiteFreno);
                velocidad = Mathf.Max(velocidad, velocidadMinima);
                restante = Mathf.Max(restante - velocidad * Time.deltaTime, 0f);
                gondola.localPosition = posicionInicial + Vector3.up * restante;
                yield return null;
            }

            gondola.localPosition = posicionInicial;
        }
    }
}
