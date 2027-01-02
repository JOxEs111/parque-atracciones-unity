using UnityEngine;
using UnityEngine.InputSystem;

public class InteractorJugador : MonoBehaviour
{
    [Header("Configuración del Raycast")]
    public Camera camara;
    public float distanciaInteraccion = 3f;

    public Lanzadera lanzaderaApuntada { get; private set; }

    void Start()
    {
        if (camara == null)
            camara = Camera.main;
    }

    void Update()
    {
        if (camara == null) return;

        DetectarInteractuable();

        var teclado = Keyboard.current;
        if (teclado != null && teclado.eKey.wasPressedThisFrame && lanzaderaApuntada != null)
        {
            IntentarInteractuar();
        }
    }

    void DetectarInteractuable()
    {
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        if (Physics.Raycast(rayo, out RaycastHit hit, distanciaInteraccion))
        {
            lanzaderaApuntada = hit.collider.GetComponentInParent<Lanzadera>();
        }
        else
        {
            lanzaderaApuntada = null;
        }
    }

    void IntentarInteractuar()
    {
        bool activada = lanzaderaApuntada.Activar();
        if (activada)
            Debug.Log("La Lanzadera activada.");
        else
            Debug.Log("La Lanzadera no está disponible ahora mismo (" + lanzaderaApuntada.estado + ").");
    }
}