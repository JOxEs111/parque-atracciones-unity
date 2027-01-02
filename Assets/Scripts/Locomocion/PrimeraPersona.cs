using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PrimeraPersona : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 2.5f;
    public float gravedad = -9.81f;

    [Header("Cámara")]
    public Transform camara;
    public float sensibilidadRaton = 0.15f;
    public float limiteVertical = 80f;

    private CharacterController controller;
    private Vector3 velocidadVertical;
    private float rotacionX = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (camara == null && Camera.main != null)
            camara = Camera.main.transform;

        BloquearCursor(true);
    }

    void Update()
    {
        GestionarCursor();
        if (Cursor.lockState != CursorLockMode.Locked) return;

        RotarCamara();
        MoverJugador();
    }

    void GestionarCursor()
    {
        var teclado = Keyboard.current;
        var raton = Mouse.current;

        if (teclado != null && teclado.escapeKey.wasPressedThisFrame)
            BloquearCursor(false);
        else if (raton != null && raton.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            BloquearCursor(true);
    }

    void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }

    void RotarCamara()
    {
        var raton = Mouse.current;
        if (raton == null || camara == null) return;

        Vector2 delta = raton.delta.ReadValue() * sensibilidadRaton;

        // Giro horizontal del jugador
        transform.Rotate(Vector3.up * delta.x);

        // Giro vertical solo de la cámara
        rotacionX -= delta.y;
        rotacionX = Mathf.Clamp(rotacionX, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(rotacionX, 0f, 0f);
    }

    void MoverJugador()
    {
        var teclado = Keyboard.current;
        if (teclado == null) return;

        float x = 0f;
        float z = 0f;

        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) x -= 1f;
        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) x += 1f;
        if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) z -= 1f;
        if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) z += 1f;

        Vector3 direccion = (transform.right * x + transform.forward * z).normalized;
        Vector3 desplazamiento = direccion * velocidad;

        if (controller.isGrounded && velocidadVertical.y < 0f)
            velocidadVertical.y = -2f;

        velocidadVertical.y += gravedad * Time.deltaTime;
        desplazamiento.y = velocidadVertical.y;

        controller.Move(desplazamiento * Time.deltaTime);
    }
}