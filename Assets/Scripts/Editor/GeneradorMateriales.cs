using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;

/// <summary>
/// Único sitio donde se crean los materiales comunes. Los demás generadores los cargan
/// con UtilPrefabs.CargarMaterial. Para cambiar un color, se cambia aquí y se vuelve a ejecutar.
/// </summary>
public static class GeneradorMateriales
{
    public const string Menu = "Parque/1. Materiales comunes";

    [MenuItem(Menu, priority = 1)]
    public static void Generar()
    {
        UtilPrefabs.AsegurarCarpeta(UtilPrefabs.CarpetaMateriales);

        // Suelos
        Crear("M_S1", "F2C4CC"); // adoquín rosa
        Crear("M_S2", "E4E4E4"); // adoquín gris
        Crear("M_S3", "C5DFAE"); // césped
        Crear("M_S4", "8C8C8C"); // bordillo
        Crear("M_S5", "B8B4AC"); // hormigón: rampa y plataforma

        // Compartidos por el resto de bloques
        Crear("M_Pared", "D9B38C");
        Crear("M_Tejado", "8D4A1F");
        Crear("M_Metal", "8A9299");
        Crear("M_Madera", "9C6B3F");
        Crear("M_Follaje", "6E9E55"); // copas y plantas, más oscuro que el césped
        Crear("M_Rojo", "C4473D");    // acento: arco, tornos, máquinas expendedoras
        Crear("M_Vidrio", "BCDCEC", 0.35f);
        Crear("M_Agua", "8CC4EA", 0.75f);

        AssetDatabase.SaveAssets();
        Debug.Log($"Materiales comunes generados en {UtilPrefabs.CarpetaMateriales}.");
    }

    static void Crear(string nombre, string hex, float alfa = 1f)
    {
        var ruta = $"{UtilPrefabs.CarpetaMateriales}/{nombre}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, ruta);
        }

        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        color.a = alfa;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 0f);
        material.SetFloat("_Surface", alfa < 1f ? 1f : 0f); // 0 = opaco, 1 = transparente
        material.SetFloat("_Blend", 0f);
        BaseShaderGUI.SetMaterialKeywords(material, LitGUI.SetMaterialKeywords);
        EditorUtility.SetDirty(material);
    }
}
