using UnityEngine;
using TMPro;

public class InterfazInteraccion : MonoBehaviour
{
    [Header("Referencias")]
    public InteractorJugador interactor;
    public TextMeshProUGUI avisoAccion;

    private PanelControl panelActual;

    void Start()
    {
        if (avisoAccion != null)
            avisoAccion.gameObject.SetActive(false);
    }

    void Update()
    {
        if (interactor == null || avisoAccion == null) return;

        PanelControl panel = interactor.PanelApuntado;
        if (panel != panelActual)
        {
            if (panelActual != null) panelActual.Resaltar(false);
            if (panel != null) panel.Resaltar(true);
            panelActual = panel;
        }

        avisoAccion.gameObject.SetActive(panel != null);
        if (panel != null)
            avisoAccion.text = Aviso(panel);
    }

    static string Aviso(PanelControl panel)
    {
        if (panel.FueraDeServicio)
            return $"{panel.nombre} · Fuera de servicio";

        return panel.objetivo.Estado switch
        {
            EstadoInteractivo.EnMarcha => $"{panel.nombre} · En marcha",
            EstadoInteractivo.EnEspera => $"{panel.nombre} · En espera",
            _ => $"E · Activar {panel.nombre}"
        };
    }
}
