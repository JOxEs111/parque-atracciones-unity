using UnityEngine;

/// <summary>
/// Panel de control de una atracción. Es lo único que cambia sus colores: el botón indica el estado y el cristal
/// se ilumina mientras se mira, así que una cosa no pisa a la otra. Sin objetivo, está fuera de servicio.
/// </summary>
public class PanelControl : MonoBehaviour
{
    [Header("Atracción")]
    public string nombre;
    public Interactuable objetivo;

    [Header("Piezas del panel")]
    public Renderer indicador;
    public Renderer cristal;

    [Header("Colores")]
    public Color colorDisponible = Color.green;
    public Color colorEnMarcha = Color.red;
    public Color colorEnEspera = Color.yellow;
    public Color colorFueraDeServicio = Color.gray;
    public Color colorResaltado = new Color(0.3f, 0.9f, 1f);

    Color colorCristal;

    public bool FueraDeServicio => objetivo == null;

    void Awake()
    {
        if (cristal != null) colorCristal = cristal.material.color;
    }

    void Start()
    {
        if (objetivo != null) objetivo.EstadoCambiado += Pintar;
        Pintar(objetivo != null ? objetivo.Estado : EstadoInteractivo.Disponible);
    }

    void OnDestroy()
    {
        if (objetivo != null) objetivo.EstadoCambiado -= Pintar;
    }

    public bool Activar() => objetivo != null && objetivo.Activar();

    public void Resaltar(bool resaltado)
    {
        if (cristal != null) cristal.material.color = resaltado ? colorResaltado : colorCristal;
    }

    void Pintar(EstadoInteractivo estado)
    {
        if (indicador == null) return;

        indicador.material.color = FueraDeServicio ? colorFueraDeServicio : estado switch
        {
            EstadoInteractivo.EnMarcha => colorEnMarcha,
            EstadoInteractivo.EnEspera => colorEnEspera,
            _ => colorDisponible
        };
    }
}
