using System;
using System.Collections;
using UnityEngine;

public enum EstadoInteractivo { Disponible, EnMarcha, EnEspera }

/// <summary>
/// Algo que se activa desde un panel. Lleva el ciclo disponible, en marcha y en espera; cada hija solo define
/// lo que ocurre mientras está en marcha.
/// </summary>
public abstract class Interactuable : MonoBehaviour
{
    [Header("Ciclo")]
    public float tiempoEspera = 4f;

    public EstadoInteractivo Estado { get; private set; } = EstadoInteractivo.Disponible;
    public event Action<EstadoInteractivo> EstadoCambiado;

    public bool Activar()
    {
        if (Estado != EstadoInteractivo.Disponible) return false;

        StartCoroutine(Ciclo());
        return true;
    }

    protected abstract IEnumerator Secuencia();

    IEnumerator Ciclo()
    {
        Cambiar(EstadoInteractivo.EnMarcha);
        yield return Secuencia();

        Cambiar(EstadoInteractivo.EnEspera);
        yield return new WaitForSeconds(tiempoEspera);

        Cambiar(EstadoInteractivo.Disponible);
    }

    void Cambiar(EstadoInteractivo nuevo)
    {
        Estado = nuevo;
        EstadoCambiado?.Invoke(nuevo);
    }
}
