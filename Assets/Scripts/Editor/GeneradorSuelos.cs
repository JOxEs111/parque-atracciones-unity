using UnityEditor;
using UnityEngine;

/// <summary>Genera los prefabs S1-S6. El suelo pisable tiene la cara superior en Y=0.</summary>
public static class GeneradorSuelos
{
    const string Categoria = "Suelos";
    const float Modulo = 2f;
    const float AltoPlataforma = 0.5f;

    [MenuItem("Parque/2. Prefabs/Suelos", priority = 20)]
    public static void Generar()
    {
        Caja("S1", "M_S1", new Vector3(Modulo, 0.1f, Modulo), -0.1f); // adoquín rosa
        Caja("S2", "M_S2", new Vector3(Modulo, 0.1f, Modulo), -0.1f); // adoquín gris
        Caja("S3", "M_S3", new Vector3(Modulo, 0.1f, Modulo), -0.1f); // césped
        Caja("S4", "M_S4", new Vector3(Modulo, 0.15f, 0.2f), 0f);     // bordillo
        Rampa("S5", "M_S5");
        Caja("S6", "M_S5", new Vector3(Modulo, AltoPlataforma, Modulo), 0f); // plataforma

        AssetDatabase.SaveAssets();
        Debug.Log($"Prefabs S1-S6 generados en {UtilPrefabs.CarpetaPrefabs}/{Categoria}.");
    }

    static void Caja(string codigo, string material, Vector3 medidas, float yInferior)
    {
        var mat = UtilPrefabs.CargarMaterial(material);
        var centro = new Vector3(0f, yInferior + medidas.y / 2f, 0f);
        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.Pieza(raiz, "Malla", centro, medidas, mat);
        UtilPrefabs.Colision(raiz, centro, medidas);
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>Cuña de Y=0 (borde +Z) a la altura de la plataforma (borde -Z).</summary>
    static void Rampa(string codigo, string material)
    {
        var mat = UtilPrefabs.CargarMaterial(material);
        const float m = Modulo / 2f;
        Vector3 a = new(-m, 0, -m), b = new(m, 0, -m), c = new(m, 0, m), d = new(-m, 0, m);
        Vector3 e = new(-m, AltoPlataforma, -m), f = new(m, AltoPlataforma, -m);

        var malla = UtilPrefabs.GuardarMalla(UtilPrefabs.MallaConvexa(
            new[] { a, b, c, d },  // base
            new[] { a, b, f, e },  // trasera
            new[] { d, c, f, e },  // superficie inclinada
            new[] { a, d, e },     // lateral izquierdo
            new[] { b, c, f }      // lateral derecho
        ), Categoria, $"{codigo}_Malla");

        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.PiezaMalla(raiz, "Malla", malla, mat);
        var colision = raiz.AddComponent<MeshCollider>();
        colision.sharedMesh = malla;
        colision.convex = true;
        UtilPrefabs.Guardar(raiz, Categoria);
    }
}
