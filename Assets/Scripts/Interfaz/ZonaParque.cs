using UnityEngine;
using TMPro;

public class ZonaParque : MonoBehaviour
{
    [Header("Configuración de la Zona")]
    public string nombreZona = "Entrada / Avenida";
    public TextMeshProUGUI textoNombreZona;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && textoNombreZona != null)
        {
            textoNombreZona.text = nombreZona;
        }
    }
}