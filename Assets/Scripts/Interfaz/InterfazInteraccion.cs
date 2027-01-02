using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class InterfazInteraccion : MonoBehaviour
{
    [Header("Referencias")]
    public InteractorJugador interactor;
    public TextMeshProUGUI avisoAccion;
    public TextMeshProUGUI mensaje;

    [Header("Mensaje de estado")]
    public float duracionMensaje = 3f;

    private PanelControl panelActual;
    private float temporizadorMensaje;
    private readonly List<PanelControl> panelesSuscritos = new List<PanelControl>();
    private readonly List<System.Action<EstadoInteractivo>> manejadores = new List<System.Action<EstadoInteractivo>>();

    void Start()
    {
        if (avisoAccion != null)
            avisoAccion.gameObject.SetActive(false);

        if (mensaje != null)
            mensaje.gameObject.SetActive(false);

        PanelControl[] paneles = FindObjectsByType<PanelControl>();
        
        foreach (PanelControl panel in paneles)
        {
            if (panel.objetivo == null) continue;

            PanelControl panelLocal = panel;
            System.Action<EstadoInteractivo> manejador = estado => MostrarMensaje(panelLocal, estado);
            panel.objetivo.EstadoCambiado += manejador;

            panelesSuscritos.Add(panel);
            manejadores.Add(manejador);
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < panelesSuscritos.Count; i++)
        {
            if (panelesSuscritos[i] != null && panelesSuscritos[i].objetivo != null)
                panelesSuscritos[i].objetivo.EstadoCambiado -= manejadores[i];
        }
    }

    void Update()
    {
        ActualizarMensaje();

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

    void MostrarMensaje(PanelControl panel, EstadoInteractivo estado)
    {
        if (mensaje == null) return;

        mensaje.text = estado switch
        {
            EstadoInteractivo.EnMarcha => $"{panel.nombre} · En marcha",
            EstadoInteractivo.EnEspera => $"{panel.nombre} · En espera",
            _ => $"{panel.nombre} · Disponible"
        };

        mensaje.gameObject.SetActive(true);
        temporizadorMensaje = duracionMensaje;
    }

    void ActualizarMensaje()
    {
        if (mensaje == null || !mensaje.gameObject.activeSelf) return;

        temporizadorMensaje -= Time.deltaTime;
        if (temporizadorMensaje <= 0f)
            mensaje.gameObject.SetActive(false);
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