using UnityEngine;
using UnityEngine.InputSystem;

public class InteractorJugador : MonoBehaviour
{
    [Header("Configuración del Raycast")]
    public Camera camara;
    public float distanciaInteraccion = 3f;

    void Start()
    {
        if (camara == null)
            camara = Camera.main;
    }

    void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null || camara == null) return;

        if (teclado.eKey.wasPressedThisFrame)
        {
            IntentarInteractuar();
        }
    }

    void IntentarInteractuar()
    {
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        if (Physics.Raycast(rayo, out RaycastHit hit, distanciaInteraccion))
        {
            Lanzadera lanzadera = hit.collider.GetComponentInParent<Lanzadera>();
            if (lanzadera != null)
            {
                bool activada = lanzadera.Activar();
                if (activada)
                    Debug.Log("La Lanzadera activada.");
                else
                    Debug.Log("La Lanzadera no está disponible ahora mismo (" + lanzadera.estado + ").");
            }
        }
    }
}