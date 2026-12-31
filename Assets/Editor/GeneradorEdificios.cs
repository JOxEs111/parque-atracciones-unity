using System.IO;
using UnityEditor;
using UnityEngine;

public static class GeneradorEdificios
{
    private const float Grosor = 0.2f;
    private const float Ancho = 2.0f;
    private const float Alto = 3.5f;
    private const string CarpetaPrefabs = "Assets/Prefabs/edificios";
    private const string CarpetaMateriales = "Assets/Materials/edificios";

    [MenuItem("Tools/Parque/Generar Prefabs Edificios (E1-E9)")]
    public static void GenerarTodos()
    {
        Directory.CreateDirectory(CarpetaPrefabs);
        Directory.CreateDirectory(CarpetaMateriales);

        Material matMuro = ObtenerOCrearMaterial("M_Edificio_Muro", new Color(0.82f, 0.78f, 0.72f));
        Material matMarco = ObtenerOCrearMaterial("M_Edificio_Marco", new Color(0.28f, 0.30f, 0.33f));
        Material matCristal = ObtenerOCrearMaterial("M_Edificio_Cristal", new Color(0.55f, 0.80f, 0.92f));
        Material matTejado = ObtenerOCrearMaterial("M_Edificio_Tejado", new Color(0.58f, 0.24f, 0.20f));

        GuardarPrefab(CrearPared("E1_Pared", Ancho, Alto, Grosor, matMuro));
        GuardarPrefab(CrearEsquina("E2_Esquina", Ancho, Alto, Grosor, matMuro));
        GuardarPrefab(CrearParedConHueco("E3_ParedConHueco", Ancho, Alto, Grosor, 1.0f, 2.2f, matMuro));
        GuardarPrefab(CrearParedAcristalada("E4_ParedAcristalada", Ancho, Alto, Grosor, matMarco, matCristal));
        GuardarPrefab(CrearPuerta("E5_Puerta", Ancho, Alto, Grosor, matMarco, matMuro));
        GuardarPrefab(CrearVentana("E6_Ventana", Ancho, Alto, Grosor, matMarco, matCristal, matMuro));
        GuardarPrefab(CrearTejado("E7_Tejado", Ancho, 0.5f, matTejado));
        GuardarPrefab(CrearCupula("E8_Cupula", Ancho, 3.0f, matTejado));
        GuardarPrefab(CrearMarquesina("E9_Marquesina", Ancho, 3.0f, Grosor, matMarco, matCristal));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Prefabs E1-E9 generados en " + CarpetaPrefabs);
    }

    private static GameObject CrearRaiz(string nombre)
    {
        var go = new GameObject(nombre);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return go;
    }

    private static GameObject CrearBloque(string nombre, Transform padre, Vector3 tamano, Vector3 centroBaseY0, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localScale = tamano;
        go.transform.localPosition = centroBaseY0 + new Vector3(0f, tamano.y * 0.5f, 0f);

        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;

        // Reemplaza BoxCollider por MeshCollider no convexo según estándar del kit
        var box = go.GetComponent<BoxCollider>();
        if (box != null) Object.DestroyImmediate(box);

        var meshCol = go.AddComponent<MeshCollider>();
        meshCol.convex = false;
        return go;
    }

    private static GameObject CrearPared(string nombre, float ancho, float alto, float grosor, Material mat)
    {
        var raiz = CrearRaiz(nombre);
        CrearBloque("Malla_Pared", raiz.transform, new Vector3(ancho, alto, grosor), Vector3.zero, mat);
        return raiz;
    }

    private static GameObject CrearEsquina(string nombre, float ancho, float alto, float grosor, Material mat)
    {
        var raiz = CrearRaiz(nombre);
        // Tramo en X
        CrearBloque("Tramo_X", raiz.transform, new Vector3(ancho, alto, grosor), new Vector3(0f, 0f, -ancho * 0.5f + grosor * 0.5f), mat);
        // Tramo en Z conectado a 90°
        CrearBloque("Tramo_Z", raiz.transform, new Vector3(grosor, alto, ancho), new Vector3(-ancho * 0.5f + grosor * 0.5f, 0f, 0f), mat);
        return raiz;
    }

    private static GameObject CrearParedConHueco(string nombre, float ancho, float alto, float grosor, float huecoAncho, float huecoAlto, Material mat)
    {
        var raiz = CrearRaiz(nombre);
        float lado = (ancho - huecoAncho) * 0.5f;
        float dintelAlto = Mathf.Max(0.1f, alto - huecoAlto);

        if (lado > 0.01f)
        {
            CrearBloque("Jamba_Izq", raiz.transform, new Vector3(lado, alto, grosor), new Vector3(-(huecoAncho * 0.5f + lado * 0.5f), 0f, 0f), mat);
            CrearBloque("Jamba_Der", raiz.transform, new Vector3(lado, alto, grosor), new Vector3(huecoAncho * 0.5f + lado * 0.5f, 0f, 0f), mat);
        }
        CrearBloque("Dintel", raiz.transform, new Vector3(huecoAncho, dintelAlto, grosor), new Vector3(0f, huecoAlto, 0f), mat);
        return raiz;
    }

    private static GameObject CrearParedAcristalada(string nombre, float ancho, float alto, float grosor, Material matMarco, Material matCristal)
    {
        var raiz = CrearRaiz(nombre);
        float marco = 0.12f;
        CrearBloque("Base", raiz.transform, new Vector3(ancho, marco, grosor), Vector3.zero, matMarco);
        CrearBloque("Superior", raiz.transform, new Vector3(ancho, marco, grosor), new Vector3(0f, alto - marco, 0f), matMarco);
        CrearBloque("Izq", raiz.transform, new Vector3(marco, alto - marco * 2f, grosor), new Vector3(-ancho * 0.5f + marco * 0.5f, marco, 0f), matMarco);
        CrearBloque("Der", raiz.transform, new Vector3(marco, alto - marco * 2f, grosor), new Vector3(ancho * 0.5f - marco * 0.5f, marco, 0f), matMarco);
        CrearBloque("Cristal", raiz.transform, new Vector3(ancho - marco * 2f, alto - marco * 2f, 0.04f), new Vector3(0f, marco, 0f), matCristal);
        return raiz;
    }

    private static GameObject CrearPuerta(string nombre, float ancho, float alto, float grosor, Material matMarco, Material matHoja)
    {
        var raiz = CrearParedConHueco(nombre, ancho, alto, grosor, 1.0f, 2.2f, matMarco);
        CrearBloque("Hoja_Puerta", raiz.transform, new Vector3(0.92f, 2.15f, 0.08f), Vector3.zero, matHoja);
        return raiz;
    }

    private static GameObject CrearVentana(string nombre, float ancho, float alto, float grosor, Material matMarco, Material matCristal, Material matMuro)
    {
        float antepecho = 1.0f;
        float ventAlto = 1.4f;
        var raiz = CrearRaiz(nombre);

        CrearBloque("Antepecho", raiz.transform, new Vector3(ancho, antepecho, grosor), Vector3.zero, matMuro);
        CrearBloque("Dintel", raiz.transform, new Vector3(ancho, alto - antepecho - ventAlto, grosor), new Vector3(0f, antepecho + ventAlto, 0f), matMuro);
        CrearBloque("Jamba_Izq", raiz.transform, new Vector3(0.5f, ventAlto, grosor), new Vector3(-0.75f, antepecho, 0f), matMuro);
        CrearBloque("Jamba_Der", raiz.transform, new Vector3(0.5f, ventAlto, grosor), new Vector3(0.75f, antepecho, 0f), matMuro);
        CrearBloque("Marco_Ventana", raiz.transform, new Vector3(1.0f, ventAlto, grosor * 0.7f), new Vector3(0f, antepecho, 0f), matMarco);
        CrearBloque("Cristal_Ventana", raiz.transform, new Vector3(0.86f, ventAlto - 0.14f, 0.04f), new Vector3(0f, antepecho + 0.07f, 0f), matCristal);
        return raiz;
    }

    private static GameObject CrearTejado(string nombre, float huella, float alto, Material mat)
    {
        var raiz = CrearRaiz(nombre);
        CrearBloque("Losa_Tejado", raiz.transform, new Vector3(huella, alto, huella), Vector3.zero, mat);
        return raiz;
    }

    private static GameObject CrearCupula(string nombre, float huella, float alto, Material mat)
    {
        var raiz = CrearRaiz(nombre);
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Malla_Cupula";
        go.transform.SetParent(raiz.transform, false);
        go.transform.localScale = new Vector3(huella, alto * 2f, huella);
        go.transform.localPosition = Vector3.zero;

        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        var sph = go.GetComponent<SphereCollider>();
        if (sph != null) Object.DestroyImmediate(sph);

        var mc = go.AddComponent<MeshCollider>();
        mc.convex = false;
        return raiz;
    }

    private static GameObject CrearMarquesina(string nombre, float huella, float alto, float grosor, Material matSoporte, Material matCubierta)
    {
        var raiz = CrearRaiz(nombre);
        float posteOffset = huella * 0.5f - grosor * 0.5f;
        CrearBloque("Poste_1", raiz.transform, new Vector3(grosor, alto, grosor), new Vector3(-posteOffset, 0f, -posteOffset), matSoporte);
        CrearBloque("Poste_2", raiz.transform, new Vector3(grosor, alto, grosor), new Vector3(posteOffset, 0f, -posteOffset), matSoporte);
        CrearBloque("Cubierta", raiz.transform, new Vector3(huella, 0.15f, huella), new Vector3(0f, alto - 0.15f, 0f), matCubierta);
        return raiz;
    }

    private static Material ObtenerOCrearMaterial(string nombre, Color color)
    {
        string ruta = $"{CarpetaMateriales}/{nombre}.mat";
        var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) return existente;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    private static void GuardarPrefab(GameObject raiz)
    {
        string ruta = $"{CarpetaPrefabs}/{raiz.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        Object.DestroyImmediate(raiz);
    }
}