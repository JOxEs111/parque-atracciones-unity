using UnityEngine;
using TMPro;

public class InterfazLanzadera : MonoBehaviour
{
    [Header("Referencias")]
    public InteractorJugador interactor;
    public TextMeshProUGUI avisoAccion;

    [Header("Resaltado del panel")]
    public Color colorResaltado = new Color(1f, 0.9f, 0.4f);

    private Renderer rendererActual;
    private Color colorOriginal;
    void Start()
    {
        if (avisoAccion != null)
            avisoAccion.gameObject.SetActive(false);
    }

    void Update()
    {
        ActualizarAvisoYResaltado();
    }

    void ActualizarAvisoYResaltado()
    {
        if (interactor == null || avisoAccion == null) return;

        Lanzadera lanzadera = interactor.lanzaderaApuntada;

        if (lanzadera != null)
        {
            avisoAccion.text = "E · Activar La Lanzadera";
            avisoAccion.gameObject.SetActive(true);

            Renderer r = lanzadera.panelRenderer;
            if (r != rendererActual)
            {
                RestaurarColorPanel();
                rendererActual = r;
                if (rendererActual != null)
                {
                    colorOriginal = rendererActual.material.color;
                    rendererActual.material.color = colorResaltado;
                }
            }
        }
        else
        {
            avisoAccion.gameObject.SetActive(false);
            RestaurarColorPanel();
        }
    }

    void RestaurarColorPanel()
    {
        if (rendererActual != null)
        {
            rendererActual.material.color = colorOriginal;
            rendererActual = null;
        }
    }
}