using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera los prefabs N1-N6. Pivote en el centro de la base; las piezas largas van a lo largo de X
/// y el frente mira a +Z (rot 0 en docs/layout.json).
/// </summary>
public static class GeneradorEntrada
{
    const string Categoria = "Entrada";
    const float Modulo = 2f;
    const float AltoVerja = 2.5f;

    [MenuItem("Parque/2. Prefabs/Entrada", priority = 22)]
    public static void Generar()
    {
        Pilar("N1");
        Arco("N2");
        Verja("N3");
        PuertaVerja("N4");
        Torno("N5");
        Taquilla("N6");

        AssetDatabase.SaveAssets();
        Debug.Log($"Prefabs N1-N6 generados en {UtilPrefabs.CarpetaPrefabs}/{Categoria}.");
    }

    static void Pilar(string codigo)
    {
        var pared = UtilPrefabs.CargarMaterial("M_Pared");
        var remate = UtilPrefabs.CargarMaterial("M_Tejado");
        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.Pieza(raiz, "Basa", new Vector3(0f, 0.25f, 0f), new Vector3(1f, 0.5f, 1f), remate);
        UtilPrefabs.Pieza(raiz, "Fuste", new Vector3(0f, 3.05f, 0f), new Vector3(0.8f, 5.1f, 0.8f), pared);
        UtilPrefabs.Pieza(raiz, "Capitel", new Vector3(0f, 5.8f, 0f), new Vector3(1f, 0.4f, 1f), remate);
        UtilPrefabs.Colision(raiz, new Vector3(0f, 3f, 0f), new Vector3(1f, 6f, 1f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>
    /// Arco de 5 m entre ejes de pilares. Se coloca a Y=6, sobre los capiteles: cada pie mide 0,5 m
    /// y ocupa medio pilar, de modo que dos arcos seguidos comparten el pilar central.
    /// </summary>
    static void Arco(string codigo)
    {
        const int segmentos = 16;
        const float fondo = 0.3f; // mitad de la profundidad
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");

        static Vector3 Punto(float radioX, float radioY, int i, float z)
        {
            var angulo = Mathf.PI * i / segmentos;
            return new Vector3(radioX * Mathf.Cos(angulo), radioY * Mathf.Sin(angulo), z);
        }

        // Dovelas sin caras de unión: solo lo que se ve.
        var dovelas = new CombineInstance[segmentos];
        for (var i = 0; i < segmentos; i++)
        {
            Vector3 Ext(int j, float z) => Punto(2.5f, 2f, j, z);
            Vector3 Int(int j, float z) => Punto(2f, 1.5f, j, z);
            dovelas[i].mesh = UtilPrefabs.MallaConvexa(
                new[] { Ext(i, fondo), Ext(i + 1, fondo), Int(i + 1, fondo), Int(i, fondo) },
                new[] { Ext(i, -fondo), Ext(i + 1, -fondo), Int(i + 1, -fondo), Int(i, -fondo) },
                new[] { Ext(i, -fondo), Ext(i + 1, -fondo), Ext(i + 1, fondo), Ext(i, fondo) },
                new[] { Int(i, -fondo), Int(i + 1, -fondo), Int(i + 1, fondo), Int(i, fondo) });
        }

        var malla = new Mesh();
        malla.CombineMeshes(dovelas, true, false);
        Unwrapping.GenerateSecondaryUVSet(malla);
        foreach (var dovela in dovelas) Object.DestroyImmediate(dovela.mesh);

        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.PiezaMalla(raiz, "Malla", UtilPrefabs.GuardarMalla(malla, Categoria, $"{codigo}_Malla"), rojo);
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    static void Verja(string codigo)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var raiz = UtilPrefabs.Raiz(codigo);
        Postes(raiz, metal);
        UtilPrefabs.Pieza(raiz, "Travesaño inferior", new Vector3(0f, 0.25f, 0f), new Vector3(1.84f, 0.06f, 0.05f), metal);
        UtilPrefabs.Pieza(raiz, "Travesaño superior", new Vector3(0f, 2.1f, 0f), new Vector3(1.84f, 0.06f, 0.05f), metal);
        for (var i = 0; i < 8; i++)
            UtilPrefabs.Pieza(raiz, $"Barrote {i + 1}", new Vector3(-0.7f + 0.2f * i, 1.225f, 0f),
                new Vector3(0.03f, 2.25f, 0.03f), metal);
        ColisionVerja(raiz);
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>Puerta cerrada de dos hojas, con marco de madera para distinguirla de la verja.</summary>
    static void PuertaVerja(string codigo)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var madera = UtilPrefabs.CargarMaterial("M_Madera");
        var raiz = UtilPrefabs.Raiz(codigo);
        Postes(raiz, metal);
        foreach (var lado in new[] { -1f, 1f })
        {
            var hoja = new GameObject(lado < 0f ? "Hoja izquierda" : "Hoja derecha");
            hoja.transform.SetParent(raiz.transform, false);
            hoja.transform.localPosition = new Vector3(lado * 0.46f, 0f, 0f); // hoja de 0,88 m

            UtilPrefabs.Pieza(hoja, "Larguero exterior", new Vector3(lado * 0.4f, 1.2f, 0f), new Vector3(0.08f, 2.2f, 0.07f), madera);
            UtilPrefabs.Pieza(hoja, "Larguero interior", new Vector3(lado * -0.4f, 1.2f, 0f), new Vector3(0.08f, 2.2f, 0.07f), madera);
            foreach (var y in new[] { 0.15f, 1.1f, 2.25f })
                UtilPrefabs.Pieza(hoja, "Travesaño", new Vector3(0f, y, 0f), new Vector3(0.72f, 0.1f, 0.07f), madera);
            for (var i = -1; i <= 1; i++)
                UtilPrefabs.Pieza(hoja, "Barrote", new Vector3(0.18f * i, 1.2f, 0f), new Vector3(0.03f, 2.1f, 0.03f), metal);
            UtilPrefabs.Pieza(hoja, "Tirador", new Vector3(lado * -0.4f, 1.1f, 0f), new Vector3(0.04f, 0.3f, 0.16f), metal);
        }
        ColisionVerja(raiz);
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    static void Postes(GameObject raiz, Material material)
    {
        foreach (var x in new[] { -0.96f, 0.96f })
            UtilPrefabs.Pieza(raiz, "Poste", new Vector3(x, AltoVerja / 2f, 0f), new Vector3(0.08f, AltoVerja, 0.08f), material);
    }

    static void ColisionVerja(GameObject raiz)
        => UtilPrefabs.Colision(raiz, new Vector3(0f, AltoVerja / 2f, 0f), new Vector3(Modulo, AltoVerja, 0.1f));

    /// <summary>
    /// Mueble en X[-0,5, -0,1] y trípode hacia +X. Solo colisiona el mueble: con un torno cada 2 m
    /// quedan 1,6 m libres, y los brazos se atraviesan al pasar.
    /// </summary>
    static void Torno(string codigo)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.Pieza(raiz, "Mueble", new Vector3(-0.3f, 0.5f, 0f), new Vector3(0.36f, 1f, 0.96f), metal);
        UtilPrefabs.Pieza(raiz, "Tapa", new Vector3(-0.3f, 1.05f, 0f), new Vector3(0.4f, 0.1f, 1f), rojo);

        var eje = new Vector3(-0.05f, 0.85f, 0f);
        UtilPrefabs.Pieza(raiz, "Cabezal", eje, new Vector3(0.16f, 0.16f, 0.16f), rojo);

        // Trípode sobre un eje a 45°: un brazo horizontal cierra el paso y los otros dos cuelgan.
        const float largo = 0.55f;
        var inclinacion = new Vector3(1f, -1f, 0f).normalized;
        for (var i = 0; i < 3; i++)
        {
            var giro = Quaternion.AngleAxis(120f * i, inclinacion);
            var brazo = UtilPrefabs.Pieza(raiz, $"Brazo {i + 1}", eje + giro * Vector3.right * (largo / 2f),
                new Vector3(largo, 0.04f, 0.04f), metal);
            brazo.transform.localRotation = giro;
        }

        UtilPrefabs.Colision(raiz, new Vector3(-0.3f, 0.55f, 0f), new Vector3(0.4f, 1.1f, 1f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>
    /// Caseta cerrada de 4 x 4 m con tejado. Tiene ventanilla en los dos módulos del frente (X=-1 y X=1)
    /// para coincidir con el hueco de las tres taquillas del layout, que no está siempre en el mismo lado.
    /// </summary>
    static void Taquilla(string codigo)
    {
        const float frente = 1.6f;
        var pared = UtilPrefabs.CargarMaterial("M_Pared");
        var tejado = UtilPrefabs.CargarMaterial("M_Tejado");
        var madera = UtilPrefabs.CargarMaterial("M_Madera");
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var vidrio = UtilPrefabs.CargarMaterial("M_Vidrio");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");

        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.Pieza(raiz, "Cuerpo", new Vector3(0f, 1.6f, -0.15f), new Vector3(3.8f, 3.2f, 3.5f), pared);
        UtilPrefabs.Pieza(raiz, "Tejado", new Vector3(0f, 3.35f, 0f), new Vector3(4f, 0.3f, 4f), tejado);
        UtilPrefabs.Pieza(raiz, "Rótulo", new Vector3(0f, 2.8f, frente + 0.05f), new Vector3(3.4f, 0.4f, 0.1f), rojo);
        foreach (var x in new[] { -1f, 1f })
        {
            UtilPrefabs.Pieza(raiz, "Marco", new Vector3(x, 1.7f, frente + 0.03f), new Vector3(1.4f, 1.2f, 0.06f), metal);
            UtilPrefabs.Pieza(raiz, "Vidrio", new Vector3(x, 1.7f, frente + 0.07f), new Vector3(1.2f, 1f, 0.02f), vidrio);
            UtilPrefabs.Pieza(raiz, "Mostrador", new Vector3(x, 1.05f, frente + 0.15f), new Vector3(1.5f, 0.1f, 0.3f), madera);
        }

        // Una sola caja, que incluye el vuelo del mostrador.
        UtilPrefabs.Colision(raiz, new Vector3(0f, 1.75f, 0f), new Vector3(3.8f, 3.5f, 3.8f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }
}
