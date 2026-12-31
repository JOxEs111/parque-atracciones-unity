using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Genera Assets/Scenes/Muestrario.unity con todos los prefabs de Assets/Prefabs en fila.
/// Los prefabs nuevos aparecen al volver a ejecutarlo, en el orden del catálogo de docs/layout.json.
/// </summary>
public static class GeneradorMuestrario
{
    const string Escena = "Assets/Scenes/Muestrario.unity";
    const float Separacion = 1f;

    [Serializable] class Catalogo { public Entrada[] prefabs = Array.Empty<Entrada>(); }
    [Serializable] class Entrada { public string codigo = ""; public string nombre = ""; }

    [MenuItem("Parque/3. Muestrario", priority = 40)]
    public static void Generar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var catalogo = JsonUtility.FromJson<Catalogo>(File.ReadAllText("docs/layout.json")).prefabs;
        int Orden(string codigo)
        {
            var i = Array.FindIndex(catalogo, p => p.codigo == codigo);
            return i < 0 ? int.MaxValue : i; // los que no están en el catálogo, al final
        }

        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { UtilPrefabs.CarpetaPrefabs })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .OrderBy(p => Orden(p.name)).ThenBy(p => p.name, StringComparer.Ordinal)
            .ToArray();

        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var fila = new GameObject("Prefabs").transform;
        var rotulos = new GameObject("Rotulos").transform;
        var x = 0f;
        foreach (var prefab in prefabs)
        {
            var pieza = (GameObject)PrefabUtility.InstantiatePrefab(prefab, fila);
            var limites = Limites(pieza);
            pieza.transform.position = new Vector3(x - limites.min.x, 0f, 0f);

            var dato = catalogo.FirstOrDefault(p => p.codigo == prefab.name);
            Rotular(rotulos, prefab.name, dato == null ? prefab.name : $"{prefab.name}\n{dato.nombre}",
                new Vector3(x + limites.size.x / 2f, 0f, limites.min.z - 0.3f));
            x += Mathf.Max(limites.size.x, 1f) + Separacion;
        }

        // Cámara al inicio de la fila; el resto se recorre en la vista de escena.
        var camara = Camera.main.transform;
        camara.position = new Vector3(Mathf.Min(x - Separacion, 17f) / 2f, 6f, -11f);
        camara.rotation = Quaternion.Euler(28f, 0f, 0f);

        UtilPrefabs.AsegurarCarpeta("Assets/Scenes");
        if (!EditorSceneManager.SaveScene(escena, Escena))
            throw new InvalidOperationException($"No se pudo guardar {Escena}.");
        Debug.Log($"Muestrario generado con {prefabs.Length} prefabs: {string.Join(", ", prefabs.Select(p => p.name))}.");
    }

    static Bounds Limites(GameObject pieza)
    {
        var renderers = pieza.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
        var limites = renderers[0].bounds;
        foreach (var r in renderers) limites.Encapsulate(r.bounds);
        return limites;
    }

    static void Rotular(Transform padre, string nombre, string texto, Vector3 posicion)
    {
        var objeto = new GameObject($"Rotulo {nombre}", typeof(MeshRenderer), typeof(TextMesh));
        objeto.transform.SetParent(padre, false);
        objeto.transform.SetPositionAndRotation(posicion, Quaternion.Euler(90f, 0f, 0f));
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var rotulo = objeto.GetComponent<TextMesh>();
        rotulo.font = fuente;
        rotulo.text = texto;
        rotulo.fontSize = 48;
        rotulo.characterSize = 0.07f;
        rotulo.anchor = TextAnchor.UpperCenter;
        rotulo.alignment = TextAlignment.Center;
        rotulo.color = Color.black;
        objeto.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
    }
}
