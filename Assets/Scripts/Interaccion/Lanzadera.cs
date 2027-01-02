using System.Collections;
using UnityEngine;

public class Lanzadera : MonoBehaviour
{
    public enum Estado { Disponible, EnMarcha, EnEspera }

    [Header("Estado actual")]
    public Estado estado = Estado.Disponible;

    [Header("Referencias")]
    [Tooltip("Objeto hijo que representa la góndola que sube y baja")]
    public Transform gondola;
    [Tooltip("Renderer del panel para cambiar su color como feedback")]
    public Renderer panelRenderer;

    [Header("Movimiento (63 m según esquema)")]
    public float alturaMaxima = 63f;
    public float velocidadSubida = 12f;
    public float tiempoArriba = 2f;
    public float velocidadCaida = 35f;
    public float tiempoEspera = 4f;

    private Vector3 posicionInicial;

    void Start()
    {
        if (gondola != null)
            posicionInicial = gondola.localPosition;

        ActualizarColorPanel();
    }

    public bool Activar()
    {
        if (estado != Estado.Disponible) return false;

        StartCoroutine(CicloLanzadera());
        return true;
    }

    private IEnumerator CicloLanzadera()
    {
        estado = Estado.EnMarcha;
        ActualizarColorPanel();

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

        // 4. Tiempo en espera antes de poder relanzar
        estado = Estado.EnEspera;
        ActualizarColorPanel();
        yield return new WaitForSeconds(tiempoEspera);

        estado = Estado.Disponible;
        ActualizarColorPanel();
    }

    private void ActualizarColorPanel()
    {
        if (panelRenderer == null) return;

        switch (estado)
        {
            case Estado.Disponible:
                panelRenderer.material.color = Color.green;
                break;
            case Estado.EnMarcha:
                panelRenderer.material.color = Color.red;
                break;
            case Estado.EnEspera:
                panelRenderer.material.color = Color.yellow;
                break;
        }
    }
}