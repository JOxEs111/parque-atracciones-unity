using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera los prefabs E1-E9 según docs/convenciones_edificios.md. En las paredes el pivote está en la cara
/// exterior, que mira a +Z, y el grosor va hacia -Z.
/// </summary>
public static class GeneradorEdificios
{
    private const float Grosor = 0.2f;
    private const float Ancho = 2.0f;
    private const float Alto = 3.5f;
    private const float EjePared = -Grosor * 0.5f; // Z del centro del grosor
    private const float GrosorFondo = 0.03f;       // panel opaco pegado a la cara interior
    private const string Categoria = "Edificios";

    // Hijos de E2, en -X y en +X. GeneradorEscena los busca por nombre.
    public const string CantoneraIzq = "Cantonera_Izq", CantoneraDer = "Cantonera_Der";

    [MenuItem("Parque/2. Prefabs/Edificios", priority = 21)]
    public static void Generar()
    {
        Material matMuro = UtilPrefabs.CargarMaterial("M_Pared");
        Material matMarco = UtilPrefabs.CargarMaterial("M_Metal");
        Material matCristal = UtilPrefabs.CargarMaterial("M_Vidrio");
        Material matTejado = UtilPrefabs.CargarMaterial("M_Tejado");
        Material matMadera = UtilPrefabs.CargarMaterial("M_Madera");

        UtilPrefabs.Guardar(CrearPared("E1", Ancho, Alto, Grosor, matMuro), Categoria);
        UtilPrefabs.Guardar(CrearEsquina("E2", Ancho - Grosor, Alto, Grosor, matMuro, matTejado), Categoria);
        UtilPrefabs.Guardar(CrearVentanilla("E3", Ancho, Alto, Grosor, matMuro, matMarco, matMadera), Categoria);
        UtilPrefabs.Guardar(CrearParedAcristalada("E4", Ancho, Alto, Grosor, matMarco, matCristal), Categoria);
        UtilPrefabs.Guardar(CrearPuerta("E5", Ancho, Alto, Grosor, matMuro, matMarco, matMadera), Categoria);
        UtilPrefabs.Guardar(CrearVentana("E6", Ancho, Alto, Grosor, matMarco, matCristal, matMuro), Categoria);
        UtilPrefabs.Guardar(CrearTejado("E7", Ancho, 0.5f, matTejado), Categoria);
        UtilPrefabs.Guardar(CrearCupula("E8", Ancho * 2f, 3.0f, matTejado), Categoria);
        UtilPrefabs.Guardar(CrearMarquesina("E9", Ancho, 3.0f, Grosor, matTejado), Categoria);

        AssetDatabase.SaveAssets();
        Debug.Log($"Prefabs E1-E9 generados en {UtilPrefabs.CarpetaPrefabs}/{Categoria}.");
    }

    /// <summary>Cubo sin collider, colocado por el centro de su base.</summary>
    private static GameObject CrearBloque(string nombre, GameObject padre, Vector3 tamano, Vector3 centroBase, Material mat)
        => UtilPrefabs.Pieza(padre, nombre, centroBase + new Vector3(0f, tamano.y * 0.5f, 0f), tamano, mat);

    /// <summary>Una sola caja con las medidas de la pared, también si tiene hueco: los edificios no son visitables.</summary>
    private static void ColisionPared(GameObject raiz, float ancho, float alto, float grosor)
        => UtilPrefabs.Colision(raiz, new Vector3(0f, alto * 0.5f, EjePared), new Vector3(ancho, alto, grosor));

    /// <summary>Tapa un hueco por detrás para que no se vea el interior, que está vacío.</summary>
    private static void CrearFondo(GameObject raiz, float ancho, float alto, float yInferior, float grosor, Material mat)
        => CrearBloque("Fondo", raiz, new Vector3(ancho, alto, GrosorFondo), new Vector3(0f, yInferior, -grosor + GrosorFondo * 0.5f), mat);

    private static GameObject CrearPared(string nombre, float ancho, float alto, float grosor, Material mat)
    {
        var raiz = UtilPrefabs.Raiz(nombre);
        CrearBloque("Malla_Pared", raiz, new Vector3(ancho, alto, grosor), new Vector3(0f, 0f, EjePared), mat);
        ColisionPared(raiz, ancho, alto, grosor);
        return raiz;
    }

    /// <summary>
    /// Pared recta más corta, que acaba a tope contra la cara interior de la pared contigua, y una cantonera que
    /// abraza la arista. Lleva una en cada lado: GeneradorEscena desactiva la que no cae en la esquina.
    /// </summary>
    private static GameObject CrearEsquina(string nombre, float ancho, float alto, float grosor, Material matMuro, Material matCantonera)
    {
        float relieve = 0.05f;
        float lado = grosor + relieve;
        float cantoneraX = (ancho + lado) * 0.5f;

        var raiz = CrearPared(nombre, ancho, alto, grosor, matMuro);
        CrearBloque(CantoneraIzq, raiz, new Vector3(lado, alto, lado), new Vector3(-cantoneraX, 0f, relieve - lado * 0.5f), matCantonera);
        CrearBloque(CantoneraDer, raiz, new Vector3(lado, alto, lado), new Vector3(cantoneraX, 0f, relieve - lado * 0.5f), matCantonera);
        return raiz;
    }

    private static GameObject CrearParedConHueco(string nombre, float ancho, float alto, float grosor, float huecoAncho, float huecoAlto, Material mat)
    {
        var raiz = UtilPrefabs.Raiz(nombre);
        float lado = (ancho - huecoAncho) * 0.5f;
        float dintelAlto = Mathf.Max(0.1f, alto - huecoAlto);

        if (lado > 0.01f)
        {
            CrearBloque("Jamba_Izq", raiz, new Vector3(lado, alto, grosor), new Vector3(-(huecoAncho * 0.5f + lado * 0.5f), 0f, EjePared), mat);
            CrearBloque("Jamba_Der", raiz, new Vector3(lado, alto, grosor), new Vector3(huecoAncho * 0.5f + lado * 0.5f, 0f, EjePared), mat);
        }
        CrearBloque("Dintel", raiz, new Vector3(huecoAncho, dintelAlto, grosor), new Vector3(0f, huecoAlto, EjePared), mat);
        ColisionPared(raiz, ancho, alto, grosor);
        return raiz;
    }

    /// <summary>Pared con un hueco a la altura del mostrador, que sale 0,25 m de la fachada.</summary>
    private static GameObject CrearVentanilla(string nombre, float ancho, float alto, float grosor, Material matMuro, Material matFondo, Material matMostrador)
    {
        float huecoAncho = 1.4f;
        float huecoAlto = 2.2f;
        float antepecho = 1.0f;
        float vuelo = 0.25f;
        float fondoMostrador = grosor - GrosorFondo + vuelo;

        var raiz = CrearParedConHueco(nombre, ancho, alto, grosor, huecoAncho, huecoAlto, matMuro);
        CrearBloque("Antepecho", raiz, new Vector3(huecoAncho, antepecho, grosor), new Vector3(0f, 0f, EjePared), matMuro);
        CrearFondo(raiz, huecoAncho, huecoAlto - antepecho, antepecho, grosor, matFondo);
        CrearBloque("Mostrador", raiz, new Vector3(huecoAncho, 0.06f, fondoMostrador), new Vector3(0f, antepecho, vuelo - fondoMostrador * 0.5f), matMostrador);
        return raiz;
    }

    private static GameObject CrearParedAcristalada(string nombre, float ancho, float alto, float grosor, Material matMarco, Material matCristal)
    {
        var raiz = UtilPrefabs.Raiz(nombre);
        float marco = 0.12f;
        CrearBloque("Base", raiz, new Vector3(ancho, marco, grosor), new Vector3(0f, 0f, EjePared), matMarco);
        CrearBloque("Superior", raiz, new Vector3(ancho, marco, grosor), new Vector3(0f, alto - marco, EjePared), matMarco);
        CrearBloque("Izq", raiz, new Vector3(marco, alto - marco * 2f, grosor), new Vector3(-ancho * 0.5f + marco * 0.5f, marco, EjePared), matMarco);
        CrearBloque("Der", raiz, new Vector3(marco, alto - marco * 2f, grosor), new Vector3(ancho * 0.5f - marco * 0.5f, marco, EjePared), matMarco);
        CrearBloque("Cristal", raiz, new Vector3(ancho - marco * 2f, alto - marco * 2f, 0.04f), new Vector3(0f, marco, EjePared), matCristal);
        CrearFondo(raiz, ancho - marco * 2f, alto - marco * 2f, marco, grosor, matMarco);
        ColisionPared(raiz, ancho, alto, grosor);
        return raiz;
    }

    private static GameObject CrearPuerta(string nombre, float ancho, float alto, float grosor, Material matMuro, Material matMarco, Material matHoja)
    {
        float huecoAncho = 1.0f;
        float huecoAlto = 2.2f;
        float marco = 0.06f;
        float hojaAncho = huecoAncho - marco * 2f;
        float hojaAlto = huecoAlto - marco;
        float marcoX = (huecoAncho - marco) * 0.5f;

        var raiz = CrearParedConHueco(nombre, ancho, alto, grosor, huecoAncho, huecoAlto, matMuro);
        // El marco sobresale 3 cm de la fachada y la hoja lo rellena sin rendijas
        CrearBloque("Marco_Izq", raiz, new Vector3(marco, huecoAlto, 0.18f), new Vector3(-marcoX, 0f, -0.06f), matMarco);
        CrearBloque("Marco_Der", raiz, new Vector3(marco, huecoAlto, 0.18f), new Vector3(marcoX, 0f, -0.06f), matMarco);
        CrearBloque("Marco_Sup", raiz, new Vector3(hojaAncho, marco, 0.18f), new Vector3(0f, hojaAlto, -0.06f), matMarco);
        CrearBloque("Hoja_Puerta", raiz, new Vector3(hojaAncho, hojaAlto, 0.08f), new Vector3(0f, 0f, EjePared), matHoja);
        CrearBloque("Tirador", raiz, new Vector3(0.04f, 0.3f, 0.08f), new Vector3(0.34f, 0.95f, -0.02f), matMarco);
        return raiz;
    }

    private static GameObject CrearVentana(string nombre, float ancho, float alto, float grosor, Material matMarco, Material matCristal, Material matMuro)
    {
        float antepecho = 1.0f;
        float ventAlto = 1.4f;
        var raiz = UtilPrefabs.Raiz(nombre);

        CrearBloque("Antepecho", raiz, new Vector3(ancho, antepecho, grosor), new Vector3(0f, 0f, EjePared), matMuro);
        CrearBloque("Dintel", raiz, new Vector3(ancho, alto - antepecho - ventAlto, grosor), new Vector3(0f, antepecho + ventAlto, EjePared), matMuro);
        CrearBloque("Jamba_Izq", raiz, new Vector3(0.5f, ventAlto, grosor), new Vector3(-0.75f, antepecho, EjePared), matMuro);
        CrearBloque("Jamba_Der", raiz, new Vector3(0.5f, ventAlto, grosor), new Vector3(0.75f, antepecho, EjePared), matMuro);
        CrearBloque("Marco_Ventana", raiz, new Vector3(1.0f, ventAlto, grosor * 0.7f), new Vector3(0f, antepecho, EjePared), matMarco);
        // Delante del marco, que es macizo y hace de fondo
        CrearBloque("Cristal_Ventana", raiz, new Vector3(0.86f, ventAlto - 0.14f, 0.02f), new Vector3(0f, antepecho + 0.07f, -0.02f), matCristal);
        ColisionPared(raiz, ancho, alto, grosor);
        return raiz;
    }

    private static GameObject CrearTejado(string nombre, float huella, float alto, Material mat)
    {
        var raiz = UtilPrefabs.Raiz(nombre);
        CrearBloque("Losa_Tejado", raiz, new Vector3(huella, alto, huella), Vector3.zero, mat);
        UtilPrefabs.Colision(raiz, new Vector3(0f, alto * 0.5f, 0f), new Vector3(huella, alto, huella));
        return raiz;
    }

    /// <summary>Media esfera apoyada en Y=0. GeneradorEscena ajusta su planta; la altura no cambia.</summary>
    private static GameObject CrearCupula(string nombre, float huella, float alto, Material mat)
    {
        var raiz = UtilPrefabs.Raiz(nombre);
        var malla = UtilPrefabs.GuardarMalla(MallaCupula(huella * 0.5f, alto), Categoria, $"{nombre}_Malla");
        UtilPrefabs.PiezaMalla(raiz, "Malla_Cupula", malla, mat);
        UtilPrefabs.Colision(raiz, new Vector3(0f, alto * 0.5f, 0f), new Vector3(huella, alto, huella));
        return raiz;
    }

    /// <summary>Sin cara inferior: siempre va sobre un tejado.</summary>
    private static Mesh MallaCupula(float radio, float alto)
    {
        const int gajos = 24, franjas = 6;
        Vector3 Punto(int gajo, int franja)
        {
            float longitud = 2f * Mathf.PI * (gajo % gajos) / gajos;
            float latitud = 0.5f * Mathf.PI * franja / franjas;
            return new Vector3(radio * Mathf.Cos(latitud) * Mathf.Cos(longitud), alto * Mathf.Sin(latitud),
                radio * Mathf.Cos(latitud) * Mathf.Sin(longitud));
        }

        var caras = new List<Vector3[]>();
        for (var g = 0; g < gajos; g++)
        {
            for (var f = 0; f < franjas - 1; f++)
                caras.Add(new[] { Punto(g, f), Punto(g + 1, f), Punto(g + 1, f + 1), Punto(g, f + 1) });
            caras.Add(new[] { new Vector3(0f, alto, 0f), Punto(g, franjas - 1), Punto(g + 1, franjas - 1) });
        }
        return UtilPrefabs.MallaConvexa(caras.ToArray());
    }

    /// <summary>Solo la cubierta, con la cara superior en Y=alto: los postes los pone GeneradorEscena.</summary>
    private static GameObject CrearMarquesina(string nombre, float huella, float alto, float canto, Material mat)
    {
        var raiz = UtilPrefabs.Raiz(nombre);
        CrearBloque("Cubierta", raiz, new Vector3(huella, canto, huella), new Vector3(0f, alto - canto, 0f), mat);
        UtilPrefabs.Colision(raiz, new Vector3(0f, alto - canto * 0.5f, 0f), new Vector3(huella, canto, huella));
        return raiz;
    }
}
