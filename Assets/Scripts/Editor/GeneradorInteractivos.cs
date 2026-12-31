using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera los prefabs I1-I7. Pivote en el centro de la base. Lo que se anima es un hijo no estático con el
/// pivote en su punto de giro o de escala (Chorro, Brazo, Asientos); I3 e I7 se desplazan moviendo la raíz.
/// </summary>
public static class GeneradorInteractivos
{
    const string Categoria = "Interactivos";

    // Top Spin: el brazo cuelga del eje de giro y lleva la góndola en el extremo.
    const float AltoEje = 9.5f;
    const float LargoBrazo = 7.5f;
    const float AltoPivoteGondola = 1f; // altura del eje propio de la góndola sobre su base

    /// <summary>Altura a la que se coloca I7 con los brazos en reposo (hacia abajo).</summary>
    public const float AlturaGondolaTopSpin = AltoEje - LargoBrazo - AltoPivoteGondola;

    [MenuItem("Parque/2. Prefabs/Interactivos", priority = 24)]
    public static void Generar()
    {
        var chorro = UtilPrefabs.GuardarMalla(TroncoDeCono(8, 0.5f, 0.2f), Categoria, "Chorro_Malla");

        Panel("I1");
        TorreLanzadera("I2");
        GondolaLanzadera("I3");
        SurtidorCentral("I4", chorro);
        SurtidorLineal("I5", chorro);
        SoporteTopSpin("I6");
        GondolaTopSpin("I7");

        AssetDatabase.SaveAssets();
        Debug.Log($"Prefabs I1-I7 generados en {UtilPrefabs.CarpetaPrefabs}/{Categoria}. " +
            $"La góndola de Top Spin (I7) se coloca a Y={AlturaGondolaTopSpin}.");
    }

    /// <summary>Atril con la pantalla inclinada hacia -Z, el lado del visitante.</summary>
    static void Panel(string codigo)
    {
        const float inclinacion = 35f;
        const float altoCabezal = 0.972f; // la esquina superior queda a 1,2 m
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var pared = UtilPrefabs.CargarMaterial("M_Pared");
        var vidrio = UtilPrefabs.CargarMaterial("M_Vidrio");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var giro = Quaternion.Euler(inclinacion, 0f, 0f);

        var raiz = UtilPrefabs.Raiz(codigo);
        UtilPrefabs.Pieza(raiz, "Base", new Vector3(0f, 0.03f, 0f), new Vector3(1f, 0.06f, 0.5f), metal);

        // Pie con la cara superior inclinada, que termina dentro del cabezal.
        const float x = 0.3f, zFrente = -0.12f, zFondo = 0.13f;
        var pendiente = 1f / Mathf.Tan(inclinacion * Mathf.Deg2Rad);
        float yFrente = altoCabezal + zFrente * pendiente, yFondo = altoCabezal + zFondo * pendiente;
        Vector3 a = new(-x, 0f, zFrente), b = new(x, 0f, zFrente), c = new(x, 0f, zFondo), d = new(-x, 0f, zFondo);
        Vector3 e = new(-x, yFrente, zFrente), f = new(x, yFrente, zFrente), g = new(x, yFondo, zFondo), h = new(-x, yFondo, zFondo);
        var pie = UtilPrefabs.GuardarMalla(UtilPrefabs.MallaConvexa(
            new[] { a, b, c, d }, new[] { e, f, g, h },
            new[] { a, b, f, e }, new[] { d, c, g, h },
            new[] { a, d, h, e }, new[] { b, c, g, f }), Categoria, $"{codigo}_Malla");
        UtilPrefabs.PiezaMalla(raiz, "Pie", pie, pared);

        var cabezal = UtilPrefabs.Pieza(raiz, "Cabezal", new Vector3(0f, altoCabezal, 0f), new Vector3(1f, 0.5f, 0.08f), metal);
        cabezal.transform.localRotation = giro;

        // Sin escala, para poder colgar de ella un Canvas. Su collider cubre también el cabezal.
        var pantalla = UtilPrefabs.Hijo(raiz, "Pantalla", new Vector3(0f, altoCabezal, 0f) + giro * new Vector3(0f, 0f, -0.04f));
        pantalla.transform.localRotation = giro;
        UtilPrefabs.Pieza(pantalla, "Cristal", new Vector3(-0.1f, 0f, -0.01f), new Vector3(0.7f, 0.4f, 0.02f), vidrio);
        UtilPrefabs.Pieza(pantalla, "Botón", new Vector3(0.375f, 0f, -0.01f), new Vector3(0.13f, 0.13f, 0.02f), rojo);
        UtilPrefabs.Colision(pantalla, new Vector3(0f, 0f, 0.03f), new Vector3(1f, 0.5f, 0.12f));

        // Por debajo de la pantalla, para no interceptar el raycast.
        UtilPrefabs.Colision(raiz, new Vector3(0f, 0.37f, 0f), new Vector3(1f, 0.74f, 0.5f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>
    /// Fuste de 2,6 m de lado entre Y=0,8 y Y=66,8. La góndola (hueco de 3 m, 2,5 m de alto) recorre Y=1 a Y=64
    /// entre la base y la cabeza, que son las únicas partes de 4 x 4 m.
    /// </summary>
    static void TorreLanzadera(string codigo)
    {
        const float yBase = 0.8f, yCabeza = 66.8f, alto = 68f;
        const int anillos = 8;
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var pared = UtilPrefabs.CargarMaterial("M_Pared");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var raiz = UtilPrefabs.Raiz(codigo);

        const float fuste = yCabeza - yBase, centro = (yBase + yCabeza) / 2f;
        UtilPrefabs.Pieza(raiz, "Base", new Vector3(0f, yBase / 2f, 0f), new Vector3(4f, yBase, 4f), metal);
        UtilPrefabs.Pieza(raiz, "Núcleo", new Vector3(0f, centro, 0f), new Vector3(2f, fuste, 2f), pared);
        foreach (var x in new[] { -1.1f, 1.1f })
            foreach (var z in new[] { -1.1f, 1.1f })
                UtilPrefabs.Pieza(raiz, "Columna", new Vector3(x, centro, z), new Vector3(0.4f, fuste, 0.4f), metal);
        for (var i = 1; i <= anillos; i++)
            UtilPrefabs.Pieza(raiz, $"Anillo {i}", new Vector3(0f, yBase + fuste * i / (anillos + 1), 0f),
                new Vector3(2.5f, 0.4f, 2.5f), rojo);
        UtilPrefabs.Pieza(raiz, "Cabeza", new Vector3(0f, (yCabeza + alto) / 2f, 0f), new Vector3(4f, alto - yCabeza, 4f), rojo);

        UtilPrefabs.Colision(raiz, new Vector3(0f, yBase / 2f, 0f), new Vector3(4f, yBase, 4f));
        UtilPrefabs.Colision(raiz, new Vector3(0f, alto / 2f, 0f), new Vector3(2.6f, alto, 2.6f));
        UtilPrefabs.Guardar(raiz, Categoria);
    }

    /// <summary>
    /// Anillo de 6 x 6 m con hueco de 3 x 3 m (0,2 m de holgura con el fuste) y tres asientos por lado.
    /// Se mueve entera: se anima la Y de la raíz.
    /// </summary>
    static void GondolaLanzadera(string codigo)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var madera = UtilPrefabs.CargarMaterial("M_Madera");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var raiz = UtilPrefabs.Raiz(codigo);

        for (var i = 0; i < 4; i++)
        {
            // Cada lado ocupa una sola esquina, así los cuatro encajan sin solaparse.
            var lado = UtilPrefabs.Hijo(raiz, $"Lado {i + 1}", Vector3.zero);
            lado.transform.localRotation = Quaternion.Euler(0f, 90f * i, 0f);
            UtilPrefabs.Pieza(lado, "Suelo", new Vector3(-0.75f, 0.1f, 2.25f), new Vector3(4.5f, 0.2f, 1.5f), metal);
            UtilPrefabs.Pieza(lado, "Pared", new Vector3(-0.15f, 1.35f, 1.65f), new Vector3(3.3f, 2.3f, 0.3f), rojo);
            foreach (var x in new[] { -1f, 0f, 1f })
            {
                UtilPrefabs.Pieza(lado, "Asiento", new Vector3(x, 0.6f, 2.1f), new Vector3(0.8f, 0.15f, 0.6f), madera);
                UtilPrefabs.Pieza(lado, "Respaldo", new Vector3(x, 1.4f, 1.85f), new Vector3(0.8f, 1.45f, 0.1f), madera);
            }
            foreach (var x in new[] { -1.5f, 1.5f })
                UtilPrefabs.Pieza(lado, "Brazo de la barra", new Vector3(x, 1.1f, 2.1f), new Vector3(0.08f, 0.08f, 0.6f), metal);
            UtilPrefabs.Pieza(lado, "Barra", new Vector3(0f, 1.1f, 2.44f), new Vector3(3.08f, 0.08f, 0.08f), metal);
        }

        // Una sola caja: el hueco siempre lo ocupa la torre.
        UtilPrefabs.Colision(raiz, new Vector3(0f, 1.25f, 0f), new Vector3(6f, 2.5f, 6f));
        UtilPrefabs.Guardar(raiz, Categoria, false);
    }

    /// <summary>8 m con el chorro a escala 1.</summary>
    static void SurtidorCentral(string codigo, Mesh malla)
    {
        const float yChorro = 0.5f;
        var bordillo = UtilPrefabs.CargarMaterial("M_S4");
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var agua = UtilPrefabs.CargarMaterial("M_Agua");
        var raiz = UtilPrefabs.Raiz(codigo);
        CilindroVertical(raiz, "Base", 0f, 0.35f, 1.6f, bordillo);
        CilindroVertical(raiz, "Boquilla", 0.35f, yChorro - 0.35f, 0.6f, metal);

        var chorro = UtilPrefabs.Hijo(raiz, "Chorro", new Vector3(0f, yChorro, 0f));
        Agua(chorro, "Agua central", Vector3.zero, 0.5f, 8f - yChorro, malla, agua);
        for (var i = 0; i < 4; i++)
        {
            var direccion = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward;
            UtilPrefabs.Primitiva(raiz, $"Boquilla lateral {i + 1}", PrimitiveType.Cylinder,
                direccion * 0.6f + Vector3.up * 0.425f, new Vector3(0.24f, 0.075f, 0.24f), metal);
            Agua(chorro, $"Agua lateral {i + 1}", direccion * 0.6f, 0.2f, 3f, malla, agua);
        }

        UtilPrefabs.Colision(raiz, new Vector3(0f, yChorro / 2f, 0f), new Vector3(1.6f, yChorro, 1.6f));
        UtilPrefabs.Guardar(raiz, Categoria, true, chorro);
    }

    /// <summary>3 m con el chorro a escala 1.</summary>
    static void SurtidorLineal(string codigo, Mesh malla)
    {
        const float yChorro = 0.3f;
        var raiz = UtilPrefabs.Raiz(codigo);
        CilindroVertical(raiz, "Base", 0f, 0.2f, 0.8f, UtilPrefabs.CargarMaterial("M_S4"));
        CilindroVertical(raiz, "Boquilla", 0.2f, yChorro - 0.2f, 0.4f, UtilPrefabs.CargarMaterial("M_Metal"));

        var chorro = UtilPrefabs.Hijo(raiz, "Chorro", new Vector3(0f, yChorro, 0f));
        Agua(chorro, "Agua", Vector3.zero, 0.3f, 3f - yChorro, malla, UtilPrefabs.CargarMaterial("M_Agua"));

        UtilPrefabs.Colision(raiz, new Vector3(0f, yChorro / 2f, 0f), new Vector3(0.8f, yChorro, 0.8f));
        UtilPrefabs.Guardar(raiz, Categoria, true, chorro);
    }

    /// <summary>
    /// Mástil en X=0 y un brazo por cada cara, unidos por el eje. Es simétrico para que sirva a ambos lados sin
    /// girarlo (el layout no le da rotación): a 12 m entre centros, los pasadores tocan los extremos de la góndola.
    /// Los 12 m de altura son los del contrapeso en reposo.
    /// </summary>
    static void SoporteTopSpin(string codigo)
    {
        const float yZocalo = 0.4f;
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var hormigon = UtilPrefabs.CargarMaterial("M_S5");
        var pared = UtilPrefabs.CargarMaterial("M_Pared");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var raiz = UtilPrefabs.Raiz(codigo);

        UtilPrefabs.Pieza(raiz, "Zócalo", new Vector3(0f, yZocalo / 2f, 0f), new Vector3(2f, yZocalo, 4f), hormigon);
        foreach (var lado in new[] { -1f, 1f })
        {
            Vector3 pie = new(0f, yZocalo - 0.1f, lado * 1.6f), cima = new(0f, AltoEje, lado * 0.1f);
            var pata = UtilPrefabs.Pieza(raiz, "Pata", (pie + cima) / 2f,
                new Vector3(0.5f, Vector3.Distance(pie, cima), 0.5f), pared);
            pata.transform.localRotation = Quaternion.FromToRotation(Vector3.up, cima - pie);
        }
        UtilPrefabs.Pieza(raiz, "Travesaño", new Vector3(0f, 4f, 0f), new Vector3(0.4f, 0.4f, 2f), pared);
        CilindroX(raiz, "Cojinete", new Vector3(0f, AltoEje, 0f), 1.1f, 1.2f, pared);

        var brazo = UtilPrefabs.Hijo(raiz, "Brazo", new Vector3(0f, AltoEje, 0f));
        CilindroX(brazo, "Eje", Vector3.zero, 1.9f, 0.6f, metal);
        foreach (var lado in new[] { -1f, 1f })
        {
            const float yArriba = 1.5f, yAbajo = -LargoBrazo - 0.3f;
            UtilPrefabs.Pieza(brazo, "Barra", new Vector3(lado * 0.75f, (yArriba + yAbajo) / 2f, 0f),
                new Vector3(0.3f, yArriba - yAbajo, 0.6f), rojo);
            UtilPrefabs.Pieza(brazo, "Contrapeso", new Vector3(lado * 0.77f, 1.9f, 0f), new Vector3(0.4f, 1.2f, 1.6f), metal);
            CilindroX(brazo, "Pasador", new Vector3(lado * 0.9f, -LargoBrazo, 0f), 0.2f, 0.4f, metal);
        }

        UtilPrefabs.Colision(raiz, new Vector3(0f, yZocalo / 2f, 0f), new Vector3(2f, yZocalo, 4f));
        UtilPrefabs.Colision(raiz, new Vector3(0f, 5f, 0f), new Vector3(0.6f, 10f, 3.6f));
        UtilPrefabs.Guardar(raiz, Categoria, true, brazo);
    }

    /// <summary>
    /// 10 m entre extremos del eje, con dos filas de asientos. Los brazos desplazan la raíz y el hijo Asientos
    /// gira sobre su propio eje X, en el centro de la góndola.
    /// </summary>
    static void GondolaTopSpin(string codigo)
    {
        const float ancho = 9.4f;
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var madera = UtilPrefabs.CargarMaterial("M_Madera");
        var rojo = UtilPrefabs.CargarMaterial("M_Rojo");
        var raiz = UtilPrefabs.Raiz(codigo);

        var asientos = UtilPrefabs.Hijo(raiz, "Asientos", new Vector3(0f, AltoPivoteGondola, 0f));
        UtilPrefabs.Pieza(asientos, "Suelo", new Vector3(0f, -0.925f, 0f), new Vector3(ancho, 0.15f, 2f), metal);
        UtilPrefabs.Pieza(asientos, "Respaldo", new Vector3(0f, 0.05f, 0f), new Vector3(ancho - 0.2f, 1.8f, 0.2f), rojo);
        foreach (var lado in new[] { -1f, 1f })
        {
            UtilPrefabs.Pieza(asientos, "Lateral", new Vector3(lado * (ancho / 2f - 0.05f), 0.075f, 0f), new Vector3(0.1f, 1.85f, 2f), rojo);
            CilindroX(asientos, "Eje", new Vector3(lado * (ancho / 2f + 0.15f), 0f, 0f), 0.3f, 0.4f, metal);
            UtilPrefabs.Pieza(asientos, "Banco", new Vector3(0f, -0.4f, lado * 0.35f), new Vector3(ancho - 0.2f, 0.15f, 0.5f), madera);
            UtilPrefabs.Pieza(asientos, "Barra", new Vector3(0f, 0.05f, lado * 0.65f), new Vector3(ancho - 0.2f, 0.08f, 0.08f), metal);
        }
        for (var i = -2; i <= 2; i++)
            UtilPrefabs.Pieza(asientos, "Separador", new Vector3(1.55f * i, -0.1f, 0f), new Vector3(0.08f, 0.6f, 1.3f), metal);

        UtilPrefabs.Colision(asientos, Vector3.zero, new Vector3(ancho, 2f, 2f));
        UtilPrefabs.Guardar(raiz, Categoria, false);
    }

    static void Agua(GameObject chorro, string nombre, Vector3 pie, float diametro, float alto, Mesh malla, Material material)
    {
        var agua = UtilPrefabs.PiezaMalla(chorro, nombre, malla, material);
        agua.transform.localPosition = pie;
        agua.transform.localScale = new Vector3(diametro, alto, diametro);
    }

    /// <summary>Cilindro vertical apoyado en yInferior. La primitiva de Unity mide 2 m de alto.</summary>
    static void CilindroVertical(GameObject padre, string nombre, float yInferior, float alto, float diametro, Material material)
        => UtilPrefabs.Primitiva(padre, nombre, PrimitiveType.Cylinder, new Vector3(0f, yInferior + alto / 2f, 0f),
            new Vector3(diametro, alto / 2f, diametro), material);

    /// <summary>Cilindro tumbado a lo largo de X.</summary>
    static void CilindroX(GameObject padre, string nombre, Vector3 centro, float largo, float diametro, Material material)
        => UtilPrefabs.Primitiva(padre, nombre, PrimitiveType.Cylinder, centro,
            new Vector3(diametro, largo / 2f, diametro), material).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

    /// <summary>Malla de 1 m de alto con el pivote en la base.</summary>
    static Mesh TroncoDeCono(int lados, float radioInferior, float radioSuperior)
    {
        Vector3 Punto(int i, float radio, float y)
        {
            var angulo = 2f * Mathf.PI * (i % lados) / lados;
            return new Vector3(radio * Mathf.Cos(angulo), y, radio * Mathf.Sin(angulo));
        }

        var caras = new List<Vector3[]>();
        Vector3[] abajo = new Vector3[lados], arriba = new Vector3[lados];
        for (var i = 0; i < lados; i++)
        {
            abajo[i] = Punto(i, radioInferior, 0f);
            arriba[i] = Punto(i, radioSuperior, 1f);
            caras.Add(new[] { abajo[i], Punto(i + 1, radioInferior, 0f), Punto(i + 1, radioSuperior, 1f), arriba[i] });
        }
        caras.Add(abajo);
        caras.Add(arriba);
        return UtilPrefabs.MallaConvexa(caras.ToArray());
    }
}
