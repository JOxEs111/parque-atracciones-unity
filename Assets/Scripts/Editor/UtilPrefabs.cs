using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Utilidades compartidas por los generadores de prefabs de todos los bloques.
/// Uso: Raiz() -> Pieza() / PiezaMalla() -> Colision() -> Guardar().
/// </summary>
public static class UtilPrefabs
{
    public const string CarpetaPrefabs = "Assets/Prefabs";
    public const string CarpetaMateriales = "Assets/Materials/Comunes";

    const StaticEditorFlags Estatico =
        StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
        StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI |
        StaticEditorFlags.ReflectionProbeStatic;

    /// <summary>Carga un material común (por ejemplo "M_Pared"). Nunca lo crea.</summary>
    public static Material CargarMaterial(string nombre)
    {
        var ruta = $"{CarpetaMateriales}/{nombre}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material == null)
            throw new InvalidOperationException(
                $"Falta {ruta}. Ejecuta antes el menú {GeneradorMateriales.Menu}.");
        return material;
    }

    /// <summary>Objeto raíz del prefab, con el pivote en el suelo (Y=0).</summary>
    public static GameObject Raiz(string codigo) => new GameObject(codigo);

    /// <summary>Hijo vacío que sirve de pivote: lo que cuelgue de él se mueve, gira o escala desde ese punto.</summary>
    public static GameObject Hijo(GameObject padre, string nombre, Vector3 posicion)
    {
        var hijo = new GameObject(nombre);
        hijo.transform.SetParent(padre.transform, false);
        hijo.transform.localPosition = posicion;
        return hijo;
    }

    /// <summary>Añade un cubo sin collider. Centro y tamaño en metros, respecto al padre.</summary>
    public static GameObject Pieza(GameObject padre, string nombre, Vector3 centro, Vector3 medidas, Material material)
        => Primitiva(padre, nombre, PrimitiveType.Cube, centro, medidas, material);

    /// <summary>Añade una primitiva sin collider.</summary>
    public static GameObject Primitiva(GameObject padre, string nombre, PrimitiveType tipo,
        Vector3 centro, Vector3 escala, Material material)
    {
        var pieza = GameObject.CreatePrimitive(tipo);
        UnityEngine.Object.DestroyImmediate(pieza.GetComponent<Collider>());
        pieza.name = nombre;
        pieza.transform.SetParent(padre.transform, false);
        pieza.transform.localPosition = centro;
        pieza.transform.localScale = escala;
        pieza.GetComponent<MeshRenderer>().sharedMaterial = material;
        return pieza;
    }

    /// <summary>Añade una pieza con una malla propia ya guardada con GuardarMalla.</summary>
    public static GameObject PiezaMalla(GameObject padre, string nombre, Mesh malla, Material material)
    {
        var pieza = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        pieza.transform.SetParent(padre.transform, false);
        pieza.GetComponent<MeshFilter>().sharedMesh = malla;
        pieza.GetComponent<MeshRenderer>().sharedMaterial = material;
        return pieza;
    }

    /// <summary>Añade un BoxCollider en el objeto indicado.</summary>
    public static BoxCollider Colision(GameObject objeto, Vector3 centro, Vector3 medidas)
    {
        var caja = objeto.AddComponent<BoxCollider>();
        caja.center = centro;
        caja.size = medidas;
        return caja;
    }

    /// <summary>
    /// Malla de un sólido convexo a partir de sus caras. Cada cara es un polígono convexo;
    /// el orden de los vértices da igual en sentido, porque se orienta hacia fuera. 1 UV = 2 m.
    /// </summary>
    public static Mesh MallaConvexa(params Vector3[][] caras)
    {
        var interior = Vector3.zero;
        var total = 0;
        foreach (var cara in caras)
            foreach (var p in cara) { interior += p; total++; }
        interior /= total;

        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangulos = new List<int>();
        foreach (var cara in caras)
        {
            var normal = Vector3.Cross(cara[1] - cara[0], cara[2] - cara[0]);
            var haciaFuera = Vector3.Dot(normal, cara[0] - interior) > 0;
            var inicio = vertices.Count;
            foreach (var p in cara)
            {
                vertices.Add(p);
                uvs.Add(ProyectarUV(p, normal) / 2f);
            }
            for (var i = 1; i < cara.Length - 1; i++)
            {
                triangulos.Add(inicio);
                triangulos.Add(inicio + (haciaFuera ? i : i + 1));
                triangulos.Add(inicio + (haciaFuera ? i + 1 : i));
            }
        }

        var malla = new Mesh();
        malla.SetVertices(vertices);
        malla.SetUVs(0, uvs);
        malla.SetTriangles(triangulos, 0);
        malla.RecalculateNormals();
        malla.RecalculateTangents();
        malla.RecalculateBounds();
        Unwrapping.GenerateSecondaryUVSet(malla);
        return malla;
    }

    static Vector2 ProyectarUV(Vector3 p, Vector3 normal)
    {
        float x = Mathf.Abs(normal.x), y = Mathf.Abs(normal.y), z = Mathf.Abs(normal.z);
        if (y >= x && y >= z) return new Vector2(p.x, p.z);
        return x >= z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
    }

    /// <summary>Guarda la malla como asset. Si ya existe, la actualiza conservando su GUID.</summary>
    public static Mesh GuardarMalla(Mesh malla, string categoria, string nombre)
    {
        var ruta = $"{AsegurarCarpeta($"{CarpetaPrefabs}/{categoria}")}/{nombre}.asset";
        malla.name = nombre;
        var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (existente == null)
        {
            AssetDatabase.CreateAsset(malla, ruta);
            return malla;
        }
        EditorUtility.CopySerialized(malla, existente);
        EditorUtility.SetDirty(existente);
        AssetDatabase.SaveAssetIfDirty(existente);
        UnityEngine.Object.DestroyImmediate(malla);
        return existente;
    }

    /// <summary>
    /// Guarda el prefab en Assets/Prefabs/categoria/ con el nombre de la raíz y elimina el objeto temporal.
    /// Si ya existe, lo sobrescribe conservando su GUID. Usa estatico = false si se mueve el prefab
    /// entero; si solo se mueven algunas partes, pásalas en moviles y quedarán no estáticas con todos sus hijos.
    /// </summary>
    public static GameObject Guardar(GameObject raiz, string categoria, bool estatico = true,
        params GameObject[] moviles)
    {
        try
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                var fijo = estatico && !Array.Exists(moviles, m => t.IsChildOf(m.transform));
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, fijo ? Estatico : 0);
            }

            var ruta = $"{AsegurarCarpeta($"{CarpetaPrefabs}/{categoria}")}/{raiz.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ruta, out var correcto);
            if (!correcto) throw new InvalidOperationException($"No se pudo guardar {ruta}.");
            return prefab;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(raiz);
        }
    }

    /// <summary>Crea la carpeta (y las superiores) si no existe y devuelve su ruta.</summary>
    public static string AsegurarCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return ruta;
        var padre = AsegurarCarpeta(Path.GetDirectoryName(ruta).Replace('\\', '/'));
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        return ruta;
    }
}
