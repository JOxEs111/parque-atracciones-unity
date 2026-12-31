using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera los prefabs M1-M7. Pivote en el centro de la base; las piezas largas van a lo largo de X
/// y el frente mira a +Z (rot 0 en docs/layout.json).
/// </summary>
public static class GeneradorMobiliario
{
    const string Categoria = "Mobiliario";
    const float Modulo = 2f;

    [MenuItem("Parque/2. Prefabs/Mobiliario", priority = 23)]
    public static void Generar()
    {
        var esfera = UtilPrefabs.GuardarMalla(EsferaFacetada(8, 6), Categoria, "Esfera_Malla");

        Farola("M1", esfera);
        Banco("M2");
        Papelera("M3");
        Jardinera("M4", esfera);
        Arbol("M5", esfera);
        Barandilla("M6");
        MaquinaExpendedora("M7");

        AssetDatabase.SaveAssets();
        Debug.Log($"Prefabs M1-M7 generados en {UtilPrefabs.CarpetaPrefabs}/{Categoria}.");
    }

    /// <summary>Sin luz real: el globo es solo vidrio.</summary>
    static void Farola(string codigo, Mesh esfera)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var vidrio = UtilPrefabs.CargarMaterial("M_Vidrio");
        var raiz = UtilPrefabs.Raiz(codigo);
        Cilindro(raiz, "Base", 0f, 0.4f, 0.3f, metal);
        Cilindro(raiz, "Poste", 0.4f, 2.95f, 0.12f, metal);
        Cilindro(raiz, "Soporte", 3.35f, 0.1f, 0.3f, metal);
        Bola(raiz, "Globo", new Vector3(0f, 3.68f, 0f), new Vector3(0.5f, 0.5f, 0.5f), esfera, vidrio);
        Cilindro(raiz, "Remate", 3.9f, 0.1f, 0.26f, metal);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 2f, 0f), new Vector3(0.3f, 4f, 0.3f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>Respaldo en -Z: quien se sienta mira a +Z.</summary>
    static void Banco(string codigo)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var madera = UtilPrefabs.CargarMaterial("M_Madera");
        var raiz = UtilPrefabs.Raiz(codigo);
        foreach (var x in new[] { -0.8f, 0.8f })
        {
            UtilPrefabs.Pieza(raiz, "Pata", new Vector3(x, 0.2f, 0.03f), new Vector3(0.08f, 0.4f, 0.48f), metal);
            UtilPrefabs.Pieza(raiz, "Montante", new Vector3(x, 0.45f, -0.25f), new Vector3(0.08f, 0.9f, 0.06f), metal);
        }
        for (var i = 0; i < 3; i++)
            UtilPrefabs.Pieza(raiz, $"Asiento {i + 1}", new Vector3(0f, 0.425f, -0.13f + 0.17f * i),
                new Vector3(Modulo, 0.05f, 0.14f), madera);
        for (var i = 0; i < 2; i++)
            UtilPrefabs.Pieza(raiz, $"Respaldo {i + 1}", new Vector3(0f, 0.63f + 0.19f * i, -0.2f),
                new Vector3(Modulo, 0.14f, 0.05f), madera);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 0.225f, 0f), new Vector3(Modulo, 0.45f, 0.56f));
        UtilPrefabs.Colision(raiz, new Vector3(0f, 0.675f, -0.23f), new Vector3(Modulo, 0.45f, 0.1f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    static void Papelera(string codigo)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var tejado = UtilPrefabs.CargarMaterial("M_Tejado");
        var madera = UtilPrefabs.CargarMaterial("M_Madera");
        var raiz = UtilPrefabs.Raiz(codigo);
        Cilindro(raiz, "Cubo", 0f, 0.75f, 0.5f, madera);
        Cilindro(raiz, "Aro", 0.75f, 0.05f, 0.54f, metal);
        Cilindro(raiz, "Boca", 0.8f, 0.12f, 0.36f, tejado);
        Cilindro(raiz, "Tapa", 0.92f, 0.08f, 0.54f, metal);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 1f, 0.5f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>Los 0,6 m de altura incluyen las plantas.</summary>
    static void Jardinera(string codigo, Mesh esfera)
    {
        var pared = UtilPrefabs.CargarMaterial("M_Pared");
        var tejado = UtilPrefabs.CargarMaterial("M_Tejado");
        var follaje = UtilPrefabs.CargarMaterial("M_Follaje");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.Pieza(raiz, "Cajón", new Vector3(0f, 0.16f, 0f), new Vector3(0.92f, 0.32f, 0.92f), pared);
        UtilPrefabs.Pieza(raiz, "Borde", new Vector3(0f, 0.36f, 0f), new Vector3(1f, 0.08f, 1f), tejado);
        foreach (var x in new[] { -0.22f, 0.22f })
            foreach (var z in new[] { -0.22f, 0.22f })
                Bola(raiz, "Planta", new Vector3(x, 0.4f, z), new Vector3(0.46f, 0.36f, 0.46f), esfera, follaje);
        Bola(raiz, "Flor", new Vector3(0f, 0.48f, 0f), new Vector3(0.24f, 0.24f, 0.24f), esfera, rojo);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 1f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>
    /// Varios árboles están a 1 m de un edificio: por debajo de Y=4 (pared más tejado) la copa
    /// no pasa de 0,95 m de radio y solo se ensancha por encima.
    /// </summary>
    static void Arbol(string codigo, Mesh esfera)
    {
        var madera = UtilPrefabs.CargarMaterial("M_Madera");
        var follaje = UtilPrefabs.CargarMaterial("M_Follaje");
        var raiz = UtilPrefabs.Raiz(codigo);
        Cilindro(raiz, "Tronco", 0f, 3.2f, 0.36f, madera);
        Bola(raiz, "Copa baja", new Vector3(0f, 3.7f, 0f), new Vector3(1.9f, 2.2f, 1.9f), esfera, follaje);
        Bola(raiz, "Copa alta", new Vector3(0f, 5f, 0f), new Vector3(2.8f, 2f, 2.8f), esfera, follaje);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 1.6f, 0f), new Vector3(0.36f, 3.2f, 0.36f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>Postes a ±0,5 m: al encadenar módulos queda uno cada metro, sin postes dobles.</summary>
    static void Barandilla(string codigo)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var raiz = UtilPrefabs.Raiz(codigo);
        foreach (var x in new[] { -0.5f, 0.5f })
            UtilPrefabs.Pieza(raiz, "Poste", new Vector3(x, 0.52f, 0f), new Vector3(0.05f, 1.04f, 0.05f), metal);
        UtilPrefabs.Pieza(raiz, "Pasamanos", new Vector3(0f, 1.07f, 0f), new Vector3(Modulo, 0.06f, 0.08f), metal);
        foreach (var y in new[] { 0.35f, 0.7f })
            UtilPrefabs.Pieza(raiz, "Travesaño", new Vector3(0f, y, 0f), new Vector3(Modulo, 0.04f, 0.03f), metal);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 0.55f, 0f), new Vector3(Modulo, 1.1f, 0.1f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>Escaparate y teclado en +Z.</summary>
    static void MaquinaExpendedora(string codigo)
    {
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var vidrio = UtilPrefabs.CargarMaterial("M_Vidrio");
        var productos = new[]
        {
            UtilPrefabs.CargarMaterial("M_Madera"),
            UtilPrefabs.CargarMaterial("M_Follaje"),
            UtilPrefabs.CargarMaterial("M_Pared"),
        };

        var raiz = UtilPrefabs.Raiz(codigo);
        // Carcasa: fondo y marco alrededor del hueco X[-0,42, 0,2], Y[0,6, 1,75].
        UtilPrefabs.Pieza(raiz, "Fondo", new Vector3(0f, 0.95f, -0.15f), new Vector3(1f, 1.9f, 0.7f), rojo);
        UtilPrefabs.Pieza(raiz, "Zócalo", new Vector3(0f, 0.3f, 0.34f), new Vector3(1f, 0.6f, 0.28f), rojo);
        UtilPrefabs.Pieza(raiz, "Cabecera", new Vector3(0f, 1.825f, 0.34f), new Vector3(1f, 0.15f, 0.28f), rojo);
        UtilPrefabs.Pieza(raiz, "Lateral", new Vector3(-0.46f, 1.175f, 0.34f), new Vector3(0.08f, 1.15f, 0.28f), rojo);
        UtilPrefabs.Pieza(raiz, "Panel", new Vector3(0.35f, 1.175f, 0.34f), new Vector3(0.3f, 1.15f, 0.28f), rojo);

        for (var balda = 0; balda < 3; balda++)
        {
            var y = 0.62f + 0.38f * balda;
            UtilPrefabs.Pieza(raiz, $"Balda {balda + 1}", new Vector3(-0.11f, y, 0.31f), new Vector3(0.62f, 0.03f, 0.22f), metal);
            for (var i = 0; i < 3; i++)
                UtilPrefabs.Pieza(raiz, "Producto", new Vector3(-0.31f + 0.2f * i, y + 0.125f, 0.32f),
                    new Vector3(0.12f, 0.22f, 0.12f), productos[(balda + i) % productos.Length]);
        }

        UtilPrefabs.Pieza(raiz, "Vidrio", new Vector3(-0.11f, 1.175f, 0.45f), new Vector3(0.62f, 1.15f, 0.02f), vidrio);
        UtilPrefabs.Pieza(raiz, "Teclado", new Vector3(0.35f, 1.3f, 0.485f), new Vector3(0.16f, 0.24f, 0.03f), metal);
        UtilPrefabs.Pieza(raiz, "Bandeja", new Vector3(-0.11f, 0.35f, 0.485f), new Vector3(0.56f, 0.2f, 0.03f), metal);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 0.95f, 0f), new Vector3(1f, 1.9f, 1f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>Cilindro vertical apoyado en yInferior. La primitiva de Unity mide 2 m de alto.</summary>
    static void Cilindro(GameObject raiz, string nombre, float yInferior, float alto, float diametro, Material material)
        => UtilPrefabs.Primitiva(raiz, nombre, PrimitiveType.Cylinder, new Vector3(0f, yInferior + alto / 2f, 0f),
            new Vector3(diametro, alto / 2f, diametro), material);

    static void Bola(GameObject raiz, string nombre, Vector3 centro, Vector3 diametros, Mesh esfera, Material material)
    {
        var bola = UtilPrefabs.PiezaMalla(raiz, nombre, esfera, material);
        bola.transform.localPosition = centro;
        bola.transform.localScale = diametros;
    }

    /// <summary>Esfera de 1 m de diámetro con pocas caras (80 triángulos; la de Unity tiene 768).</summary>
    static Mesh EsferaFacetada(int gajos, int franjas)
    {
        Vector3 Punto(int gajo, int franja)
        {
            var longitud = 2f * Mathf.PI * (gajo % gajos) / gajos;
            var latitud = Mathf.PI * franja / franjas - Mathf.PI / 2f;
            return 0.5f * new Vector3(Mathf.Cos(latitud) * Mathf.Cos(longitud), Mathf.Sin(latitud),
                Mathf.Cos(latitud) * Mathf.Sin(longitud));
        }

        var caras = new List<Vector3[]>();
        for (var g = 0; g < gajos; g++)
        {
            caras.Add(new[] { Vector3.down * 0.5f, Punto(g, 1), Punto(g + 1, 1) });
            for (var f = 1; f < franjas - 1; f++)
                caras.Add(new[] { Punto(g, f), Punto(g + 1, f), Punto(g + 1, f + 1), Punto(g, f + 1) });
            caras.Add(new[] { Vector3.up * 0.5f, Punto(g, franjas - 1), Punto(g + 1, franjas - 1) });
        }
        return UtilPrefabs.MallaConvexa(caras.ToArray());
    }
}
