using UnityEngine;
using UnityEngine.InputSystem;

public class InteractorJugador : MonoBehaviour
{
    [Header("Configuración del Raycast")]
    public Camera camara;
    public float distanciaInteraccion = 3f;

    public PanelControl PanelApuntado { get; private set; }

    void Start()
    {
        if (camara == null)
            camara = Camera.main;
    }

    void Update()
    {
        if (camara == null) return;

        DetectarPanel();

        // Con el cursor suelto no se está jugando.
        var teclado = Keyboard.current;
        if (teclado != null && teclado.eKey.wasPressedThisFrame && PanelApuntado != null
            && Cursor.lockState == CursorLockMode.Locked)
        {
            PanelApuntado.Activar();
        }
    }

    void DetectarPanel()
    {
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        // Los triggers de las zonas no deben tapar los paneles.
        PanelApuntado = Physics.Raycast(rayo, out RaycastHit hit, distanciaInteraccion,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? hit.collider.GetComponentInParent<PanelControl>()
            : null;
    }
}
