using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Genera Assets/Scenes/Parque.unity desde docs/layout.json con instancias de los prefabs. Cada ejecución rehace
/// la escena entera: lo que se añada a mano en ella se pierde. Al terminar comprueba recorrido, tornos y solapes.
/// </summary>
public static class GeneradorEscena
{
    const string Escena = "Assets/Scenes/Parque.unity";
    const string RutaLayout = "docs/layout.json";
    const string RutaFuente = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    const int Modulo = 2;

    // Alturas de colocación que no están en el layout.
    const float AlturaArco = 6f;            // N2, sobre los capiteles
    const float AlturaGondolaLanzadera = 1f;
    const float AlturaPared = 3.5f;         // E1-E6: ahí apoya la cubierta
    const float AlturaTejado = 0.5f;        // E7
    const float GrosorPared = 0.2f;         // E1-E6, hacia dentro de la huella (docs/convenciones_edificios.md)

    // Postes de las marquesinas, desde el suelo hasta la cara inferior de E9.
    const float AltoPoste = 2.8f, LadoPoste = 0.2f;

    // Fuente: el agua queda por encima de la base de los surtidores lineales y por debajo de las boquillas.
    const float NivelAgua = 0.15f;
    const float AltoBorde = 0.35f, AnchoBorde = 0.4f;
    const float AltoCierreFuente = 3f;      // collider del borde, para que no se pueda saltar

    // Jugador: centro de la cápsula al empezar (cae hasta apoyarse) y cámara respecto a él.
    const float AlturaInicio = 1.1f, AlturaOjos = 0.6f;

    // Zonas: cada trigger se encoge para que la cápsula del jugador nunca toque dos a la vez; así, al volver
    // atrás, siempre hay una entrada nueva que actualiza el nombre.
    const float MargenZona = 0.4f, AltoZona = 4f;

    const float AltoMuro = 6f, GrosorMuro = 1f;
    const int CapaSinRaycast = 2;           // Ignore Raycast: choca, pero no tapa el rayo de interacción

    // ------------------------------------------------------------ datos de layout.json

#pragma warning disable 0649 // los rellena JsonUtility
    [Serializable] struct Punto { public float x, z; }
    [Serializable] class Poligono { public Punto[] p = Array.Empty<Punto>(); }
    [Serializable] class Pieza { public string id = "", prefab = "", controla = ""; public float x, z, rot; }
    [Serializable] class Area { public string prefab = ""; public Poligono[] huella = Array.Empty<Poligono>(); public bool con_bordillo, exterior; }
    [Serializable] class Suelos { public string @base = "", bordillo = ""; public Area[] areas = Array.Empty<Area>(); }
    [Serializable] class Cupula { public string prefab = ""; public float x, z, diametro; }
    [Serializable]
    class Edificio
    {
        public string id = "", nombre = "", prefab_base = "", cubierta = "";
        public Poligono[] huella = Array.Empty<Poligono>();
        public Pieza[] modulos = Array.Empty<Pieza>();
        public Cupula cupula = new();
    }
    [Serializable] class Marquesina { public string prefab = "", nombre = ""; public Poligono huella = new(), postes = new(); }
    [Serializable]
    class Interactivo
    {
        public string id = "", nombre = "";
        public Poligono[] huella = Array.Empty<Poligono>();
        public Pieza torre = new(), gondola = new(), rampa = new();
        public Area plataforma = new();
        public Pieza[] piezas = Array.Empty<Pieza>();
        public float altura_caida_m;
    }
    // En el layout, x y z son pares [mín, máx]: al leerlos, el mínimo queda en .x y el máximo en .z.
    [Serializable] class Zona { public string id = "", nombre = ""; public Punto x, z; }
    [Serializable] class Recorrido { public Poligono trazado = new(); }
    [Serializable]
    class Layout
    {
        public Poligono contorno = new();
        public Suelos suelos = new();
        public Edificio[] edificios = Array.Empty<Edificio>();
        public Marquesina[] marquesinas = Array.Empty<Marquesina>();
        public Pieza[] entrada = Array.Empty<Pieza>(), mobiliario = Array.Empty<Pieza>(), paneles = Array.Empty<Pieza>();
        public Interactivo[] interactivos = Array.Empty<Interactivo>();
        public Recorrido recorrido = new();
        public Zona[] zonas = Array.Empty<Zona>();
    }
#pragma warning restore 0649

    /// <summary>JsonUtility no lee listas dentro de listas: [x, z] pasa a {"x":x,"z":z} y cada polígono a {"p":[...]}.</summary>
    static Layout Leer()
    {
        const string par = @"\{""x"":[-\d.]+,""z"":[-\d.]+\}";
        var json = File.ReadAllText(RutaLayout);
        json = Regex.Replace(json, @"\[\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\]", @"{""x"":$1,""z"":$2}");
        json = Regex.Replace(json, $@"\[\s*({par}(?:\s*,\s*{par})*)\s*\]", @"{""p"":[$1]}");
        return JsonUtility.FromJson<Layout>(json);
    }

    // ------------------------------------------------------------ generación

    static Dictionary<string, GameObject> prefabs = new();
    static SortedDictionary<string, int> faltan = new(StringComparer.Ordinal);

    [MenuItem("Parque/4. Escena", priority = 41)]
    public static void Generar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var layout = Leer();
        faltan = new SortedDictionary<string, int>(StringComparer.Ordinal);
        prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { UtilPrefabs.CarpetaPrefabs })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .ToDictionary(p => p.name);

        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Ambiente();
        var jugador = GenerarJugador(layout);
        GenerarSuelos(layout);
        ColocarLista(Grupo("Entrada"), layout.entrada);
        ColocarLista(Grupo("Mobiliario"), layout.mobiliario);
        var atracciones = GenerarInteractivos(layout);
        GenerarPaneles(layout, atracciones);
        GenerarEdificios(layout);
        GenerarMarquesinas(layout);
        GenerarMuros(layout);
        var textoZona = GenerarInterfaz(layout, jugador.GetComponent<InteractorJugador>());
        GenerarZonas(layout, textoZona);

        if (!EditorSceneManager.SaveScene(escena, Escena))
            throw new InvalidOperationException($"No se pudo guardar {Escena}.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Escena, true) };
        AssetDatabase.SaveAssets();
        Debug.Log($"Escena generada en {Escena}; es la única escena del build.");

        jugador.SetActive(false); // su CharacterController contaría como obstáculo en las comprobaciones
        Physics.SyncTransforms();
        ComprobarRecorrido(layout);
        ComprobarTornos();
        ComprobarSolapes();
        jugador.SetActive(true);
        if (faltan.Count > 0)
            Debug.LogWarning($"Faltan {faltan.Count} prefabs y se han saltado {faltan.Values.Sum()} piezas: " +
                string.Join(", ", faltan.Select(f => $"{f.Key} ({f.Value})")) + ". Al generarlos, vuelve a ejecutar este menú.");
    }

    static Transform Grupo(string nombre, Transform padre = null)
    {
        var grupo = new GameObject(nombre).transform;
        grupo.SetParent(padre, false);
        return grupo;
    }

    /// <summary>Instancia un prefab enlazado. Si no existe, lo apunta para el aviso final y devuelve null.</summary>
    static GameObject Colocar(Transform padre, string codigo, float x, float y, float z, float rot = 0f, string nombre = null)
    {
        if (!prefabs.TryGetValue(codigo, out var prefab))
        {
            faltan[codigo] = faltan.GetValueOrDefault(codigo) + 1;
            return null;
        }
        var pieza = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        pieza.name = FormattableString.Invariant($"{nombre ?? codigo} ({x}, {z})");
        pieza.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, rot, 0f));
        return pieza;
    }

    static void ColocarLista(Transform padre, IEnumerable<Pieza> piezas)
    {
        foreach (var p in piezas)
            Colocar(padre, p.prefab, p.x, p.prefab == "N2" ? AlturaArco : 0f, p.z, p.rot, p.id == "" ? null : p.id);
    }

    static void Ambiente()
    {
        var sol = UnityEngine.Object.FindAnyObjectByType<Light>();
        sol.name = "Sol";
        sol.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        sol.color = new Color(1f, 0.96f, 0.88f);
        sol.intensity = 1f;
        sol.shadows = LightShadows.Soft;

        // Degradado y no cielo: así la luz ambiente no depende de generar la iluminación.
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.sun = sol;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.46f, 0.52f, 0.6f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.42f, 0.44f);
        RenderSettings.ambientGroundColor = new Color(0.27f, 0.25f, 0.23f);
    }

    /// <summary>
    /// Jugador en primera persona al principio del recorrido, mirando a la avenida (+Z). La cámara de la escena
    /// pasa a ser su hija, a la altura de los ojos.
    /// </summary>
    static GameObject GenerarJugador(Layout layout)
    {
        var inicio = layout.recorrido.trazado.p[0];
        var jugador = new GameObject("Jugador") { tag = "Player" };
        jugador.transform.position = new Vector3(inicio.x, AlturaInicio, inicio.z);

        var control = jugador.AddComponent<CharacterController>();
        control.radius = RadioCapsula;
        control.height = AltoCapsula;
        control.center = Vector3.zero;
        control.stepOffset = Escalon;
        control.skinWidth = 0.08f;

        var camara = Camera.main;
        camara.transform.SetParent(jugador.transform, false);
        camara.transform.SetLocalPositionAndRotation(new Vector3(0f, AlturaOjos, 0f), Quaternion.identity);
        camara.nearClipPlane = 0.1f;
        camara.farClipPlane = 300f;

        jugador.AddComponent<PrimeraPersona>().camara = camara.transform;
        jugador.AddComponent<InteractorJugador>().camara = camara;
        return jugador;
    }

    /// <summary>
    /// Una sola loseta por celda de 2 x 2 m: la del área que la contiene o, si no hay, la de base. Fuera del
    /// contorno solo hay suelo en las áreas marcadas como exteriores, que quedan detrás del muro invisible.
    /// </summary>
    static void GenerarSuelos(Layout layout)
    {
        var suelos = Grupo("Suelos");
        var grupos = new Dictionary<string, Transform>();
        var exteriores = layout.suelos.areas.Where(a => a.exterior).SelectMany(a => a.huella).SelectMany(Celdas);
        foreach (var celda in Celdas(layout.contorno).Union(exteriores))
        {
            var areas = layout.suelos.areas.Where(a => a.huella.Any(h => Dentro(h, celda.x, celda.y))).ToArray();
            if (areas.Length > 1) Debug.LogWarning($"Dos áreas de suelo coinciden en {celda}; se usa {areas[0].prefab}.");
            var codigo = areas.Length > 0 ? areas[0].prefab : layout.suelos.@base;
            if (!grupos.TryGetValue(codigo, out var grupo)) grupos[codigo] = grupo = Grupo(codigo, suelos);
            Colocar(grupo, codigo, celda.x, 0f, celda.y);
        }

        // Bordillo por dentro del área, para no invadir la fuente, los edificios ni el contorno.
        const float medioBordillo = 0.1f;
        var bordillos = Grupo("Bordillos", suelos);
        foreach (var huella in layout.suelos.areas.Where(a => a.con_bordillo).SelectMany(a => a.huella))
            foreach (var t in Tramos(huella))
            {
                var c = t.centro - t.fuera * medioBordillo;
                Colocar(bordillos, layout.suelos.bordillo, c.x, 0f, c.y, Rotacion(t.fuera));
            }
    }

    /// <summary>Monta las atracciones y devuelve, por su id, las que se pueden activar. Top Spin es solo decorado.</summary>
    static Dictionary<string, Interactuable> GenerarInteractivos(Layout layout)
    {
        var interactivos = Grupo("Interactivos");
        var atracciones = new Dictionary<string, Interactuable>();
        foreach (var i in layout.interactivos)
        {
            var grupo = Grupo(i.nombre, interactivos);
            GameObject gondola = null;
            if (i.torre.prefab != "")
            {
                Colocar(grupo, i.torre.prefab, i.torre.x, 0f, i.torre.z, i.torre.rot);
                gondola = Colocar(grupo, i.gondola.prefab, i.gondola.x, AlturaGondolaLanzadera, i.gondola.z, i.gondola.rot);
                Colocar(grupo, i.rampa.prefab, i.rampa.x, 0f, i.rampa.z, i.rampa.rot);
                foreach (var celda in i.plataforma.huella.SelectMany(Celdas))
                    Colocar(grupo, i.plataforma.prefab, celda.x, 0f, celda.y);
            }
            var piezas = i.piezas
                .Select(p => Colocar(grupo, p.prefab, p.x, p.prefab == "I7" ? GeneradorInteractivos.AlturaGondolaTopSpin : 0f, p.z, p.rot))
                .Where(p => p != null).ToArray();

            if (i.id == "lanzadera" && gondola != null)
            {
                var lanzadera = grupo.gameObject.AddComponent<Lanzadera>();
                lanzadera.gondola = gondola.transform;
                lanzadera.alturaMaxima = i.altura_caida_m;
                atracciones[i.id] = lanzadera;
            }
            if (i.id == "fuente")
            {
                Estanque(grupo, i.huella[0]);
                var fuente = grupo.gameObject.AddComponent<Fuente>();
                fuente.chorros = piezas.Select(p => p.transform.Find("Chorro")).Where(c => c != null).ToArray();
                atracciones[i.id] = fuente;
            }
        }
        return atracciones;
    }

    /// <summary>Paneles I1 enlazados con su atracción. El que no tiene ninguna queda fuera de servicio, con un rótulo.</summary>
    static void GenerarPaneles(Layout layout, Dictionary<string, Interactuable> atracciones)
    {
        var paneles = Grupo("Paneles");
        foreach (var p in layout.paneles)
        {
            var pieza = Colocar(paneles, p.prefab, p.x, 0f, p.z, p.rot, p.id);
            if (pieza == null) continue;

            var panel = pieza.AddComponent<PanelControl>();
            panel.nombre = layout.interactivos.First(i => i.id == p.controla).nombre;
            panel.objetivo = atracciones.GetValueOrDefault(p.controla);
            panel.indicador = pieza.transform.Find("Pantalla/Botón").GetComponent<Renderer>();
            panel.cristal = pieza.transform.Find("Pantalla/Cristal").GetComponent<Renderer>();
            if (panel.FueraDeServicio) Rotular(pieza.transform.Find("Pantalla"), "Fuera de\nservicio");
        }
    }

    /// <summary>Texto sobre el cristal de un panel, que mide 0,7 x 0,4 m y está a 2 cm de la pantalla.</summary>
    static void Rotular(Transform pantalla, string texto)
    {
        var rotulo = new GameObject("Rótulo").AddComponent<TextMeshPro>();
        rotulo.transform.SetParent(pantalla, false);
        rotulo.transform.localPosition = new Vector3(-0.1f, 0f, -0.025f);
        rotulo.rectTransform.sizeDelta = new Vector2(0.64f, 0.34f);
        rotulo.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);
        rotulo.text = texto;
        rotulo.color = Color.white;
        rotulo.alignment = TextAlignmentOptions.Center;
        rotulo.enableAutoSizing = true;
        rotulo.fontSizeMin = 0.1f;
        rotulo.fontSizeMax = 2f;
    }

    // ------------------------------------------------------------ interfaz y zonas

    /// <summary>Retícula, aviso de acción, nombre de la zona y ayuda de controles. Devuelve el texto de la zona.</summary>
    static TextMeshProUGUI GenerarInterfaz(Layout layout, InteractorJugador interactor)
    {
        var lienzo = new GameObject("Interfaz");
        lienzo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escala = lienzo.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);

        var centro = new Vector2(0.5f, 0.5f);
        var reticula = new GameObject("Reticula").AddComponent<Image>();
        Situar(reticula, lienzo.transform, centro, Vector2.zero, new Vector2(12f, 12f));
        reticula.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        var aviso = Texto(lienzo.transform, "AvisoAccion", centro, new Vector2(0f, -60f), new Vector2(700f, 60f),
            28f, TextAlignmentOptions.Center, "");

        var mensaje = Texto(lienzo.transform, "MensajeEstado", centro, new Vector2(0f, 120f), new Vector2(700f, 60f),
        26f, TextAlignmentOptions.Center, "");

        var inicio = layout.recorrido.trazado.p[0];
        var zonaInicial = layout.zonas.FirstOrDefault(z =>
            inicio.x >= z.x.x && inicio.x <= z.x.z && inicio.z >= z.z.x && inicio.z <= z.z.z);
        var nombreZona = Texto(lienzo.transform, "NombreZona", new Vector2(0f, 1f), new Vector2(220f, -45f),
            new Vector2(400f, 50f), 24f, TextAlignmentOptions.Left, zonaInicial?.nombre ?? "");

        Texto(lienzo.transform, "AyudaControles", Vector2.zero, new Vector2(240f, 105f), new Vector2(440f, 180f),
            22f, TextAlignmentOptions.BottomLeft,
            "WASD / Flechas · Moverse\nRatón · Mirar\nE · Interactuar\nClic · Capturar el ratón\nEsc · Soltar el ratón");

        var interfaz = lienzo.AddComponent<InterfazInteraccion>();
        interfaz.interactor = interactor;
        interfaz.avisoAccion = aviso;
        interfaz.mensaje = mensaje;
        return nombreZona;
    }

    static void Situar(Graphic elemento, Transform padre, Vector2 ancla, Vector2 posicion, Vector2 medidas)
    {
        var rect = elemento.rectTransform;
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = ancla;
        rect.anchoredPosition = posicion;
        rect.sizeDelta = medidas;
        elemento.raycastTarget = false;
    }

    static TextMeshProUGUI Texto(Transform padre, string nombre, Vector2 ancla, Vector2 posicion, Vector2 medidas,
        float cuerpo, TextAlignmentOptions alineacion, string contenido)
    {
        var texto = new GameObject(nombre).AddComponent<TextMeshProUGUI>();
        Situar(texto, padre, ancla, posicion, medidas);
        texto.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);
        texto.fontSize = cuerpo;
        texto.alignment = alineacion;
        texto.text = contenido;
        texto.color = Color.white;
        texto.outlineWidth = 0.2f;
        texto.outlineColor = new Color32(0, 0, 0, 220);
        return texto;
    }

    /// <summary>Un trigger sin malla por zona del layout, que al entrar escribe su nombre.</summary>
    static void GenerarZonas(Layout layout, TextMeshProUGUI texto)
    {
        var zonas = Grupo("Zonas");
        foreach (var z in layout.zonas)
        {
            var zona = Grupo(z.nombre, zonas).gameObject;
            zona.layer = CapaSinRaycast;
            zona.transform.localPosition = new Vector3((z.x.x + z.x.z) / 2f, AltoZona / 2f, (z.z.x + z.z.z) / 2f);
            var caja = zona.AddComponent<BoxCollider>();
            caja.isTrigger = true;
            caja.size = new Vector3(z.x.z - z.x.x - 2f * MargenZona, AltoZona, z.z.z - z.z.x - 2f * MargenZona);
            var nombre = zona.AddComponent<ZonaParque>();
            nombre.nombreZona = z.nombre;
            nombre.textoNombreZona = texto;
        }
    }

    /// <summary>Lámina de agua 15 cm sobre el suelo y borde por dentro de la huella.</summary>
    static void Estanque(Transform padre, Poligono huella)
    {
        var malla = UtilPrefabs.GuardarMalla(MallaAgua(huella), "Interactivos", "Agua_Malla");
        var agua = UtilPrefabs.PiezaMalla(padre.gameObject, "Agua", malla, UtilPrefabs.CargarMaterial("M_Agua"));
        agua.transform.localPosition = new Vector3(0f, NivelAgua, 0f);
        agua.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        agua.isStatic = true;

        var material = UtilPrefabs.CargarMaterial("M_S5");
        var borde = Grupo("Borde", padre);
        foreach (var franja in Franjas(huella, AnchoBorde, true))
        {
            var tramo = Grupo("Tramo", borde).gameObject;
            tramo.transform.localPosition = new Vector3(franja.center.x, 0f, franja.center.y);
            tramo.layer = CapaSinRaycast;
            UtilPrefabs.Colision(tramo, new Vector3(0f, AltoCierreFuente / 2f, 0f),
                new Vector3(franja.width, AltoCierreFuente, franja.height));
            UtilPrefabs.Pieza(tramo, "Malla", new Vector3(0f, AltoBorde / 2f, 0f),
                new Vector3(franja.width, AltoBorde, franja.height), material).isStatic = true;
        }
    }

    /// <summary>
    /// Malla continua con vértices compartidos cada 2 m, sin juntas. El contorno se mete hasta la mitad del borde,
    /// de modo que el canto del agua queda oculto dentro de él.
    /// </summary>
    static Mesh MallaAgua(Poligono huella)
    {
        var celdas = Celdas(huella).ToArray();
        var ocupadas = new HashSet<Vector2>(celdas);
        var vertices = new List<Vector3>();
        var indices = new Dictionary<Vector2, int>();
        var triangulos = new List<int>();

        int Vertice(Vector2 v)
        {
            if (indices.TryGetValue(v, out var i)) return i;
            var haciaDentro = Vector2.zero;
            foreach (var d in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(-1, -1) })
                if (ocupadas.Contains(v + d)) haciaDentro += d;
            float Signo(float n) => n == 0f ? 0f : Mathf.Sign(n);
            vertices.Add(new Vector3(v.x + Signo(haciaDentro.x) * AnchoBorde / 2f, 0f, v.y + Signo(haciaDentro.y) * AnchoBorde / 2f));
            return indices[v] = vertices.Count - 1;
        }

        foreach (var c in celdas)
        {
            int a = Vertice(c + new Vector2(-1, -1)), b = Vertice(c + new Vector2(-1, 1));
            int d = Vertice(c + new Vector2(1, 1)), e = Vertice(c + new Vector2(1, -1));
            triangulos.AddRange(new[] { a, b, d, a, d, e });
        }

        var malla = new Mesh();
        malla.SetVertices(vertices);
        malla.SetUVs(0, vertices.Select(v => new Vector2(v.x, v.z) / Modulo).ToList());
        malla.SetTriangles(triangulos, 0);
        malla.RecalculateNormals();
        malla.RecalculateTangents();
        malla.RecalculateBounds();
        return malla;
    }

    /// <summary>
    /// Taquillas con su prefab completo. En el resto, los módulos del layout, E2 en un tramo de cada esquina
    /// saliente, E1 en los demás tramos de 2 m del perímetro y la cubierta.
    /// </summary>
    static void GenerarEdificios(Layout layout)
    {
        var edificios = Grupo("Edificios");
        foreach (var e in layout.edificios)
        {
            var grupo = Grupo(e.nombre, edificios);
            var puntos = e.huella.SelectMany(h => h.p).ToArray();
            var limites = Rect.MinMaxRect(puntos.Min(p => p.x), puntos.Min(p => p.z), puntos.Max(p => p.x), puntos.Max(p => p.z));
            if (e.prefab_base != "")
            {
                Colocar(grupo, e.prefab_base, limites.center.x, 0f, limites.center.y);
                continue;
            }

            var pendientes = e.modulos.ToList();
            var esquinas = e.huella.SelectMany(h => Esquinas(h, e)).ToDictionary(q => q.tramo, q => q.haciaEsquina);
            foreach (var t in e.huella.SelectMany(Tramos))
            {
                var rot = Rotacion(t.fuera);
                if (esquinas.TryGetValue(t.centro, out var haciaEsquina))
                {
                    var c = t.centro - haciaEsquina * GrosorPared / 2f;
                    QuitarCantonera(Colocar(grupo, "E2", c.x, 0f, c.y, rot), t.fuera, haciaEsquina);
                    continue;
                }
                var modulo = ModuloEn(e, t.centro);
                pendientes.Remove(modulo);
                if (modulo != null && modulo.rot != rot)
                    Debug.LogWarning($"{e.nombre}: {modulo.prefab} en ({modulo.x}, {modulo.z}) no mira hacia fuera (rot {modulo.rot}, fachada {rot}).");
                Colocar(grupo, modulo?.prefab ?? "E1", t.centro.x, 0f, t.centro.y, modulo?.rot ?? rot);
            }
            foreach (var m in pendientes)
            {
                Debug.LogWarning($"{e.nombre}: {m.prefab} en ({m.x}, {m.z}) no está sobre la fachada.");
                Colocar(grupo, m.prefab, m.x, 0f, m.z, m.rot);
            }

            foreach (var celda in e.huella.SelectMany(Celdas))
                Colocar(grupo, e.cubierta, celda.x, AlturaPared, celda.y);
            if (e.cupula.prefab != "")
                Cubrir(grupo, e.cupula.prefab, new Vector2(e.cupula.x, e.cupula.z), Vector2.one * e.cupula.diametro,
                    AlturaPared + AlturaTejado);
        }
    }

    /// <summary>E2 trae una cantonera en cada lado: deja solo la que cae sobre la esquina.</summary>
    static void QuitarCantonera(GameObject esquina, Vector2 fuera, Vector2 haciaEsquina)
    {
        if (esquina == null) return;
        var derecha = new Vector2(fuera.y, -fuera.x); // +X de la pieza ya girada
        var sobra = Vector2.Dot(derecha, haciaEsquina) > 0f ? GeneradorEdificios.CantoneraIzq : GeneradorEdificios.CantoneraDer;
        esquina.transform.Find(sobra).gameObject.SetActive(false);
    }

    static Pieza ModuloEn(Edificio e, Vector2 centro) => Array.Find(e.modulos, m => m.x == centro.x && m.z == centro.y);

    /// <summary>
    /// En una esquina saliente las dos paredes comparten un cuadrado de GrosorPared de lado. Se lo queda una de
    /// ellas y la otra pasa a ser E2, más corta, que acaba a tope contra su cara interior. Devuelve los tramos E2
    /// y la dirección hacia su esquina. En las entrantes basta con E1: las paredes se tocan sin solaparse.
    /// </summary>
    static List<(Vector2 tramo, Vector2 haciaEsquina)> Esquinas(Poligono huella, Edificio e)
    {
        var salientes = new List<((Vector2 tramo, Vector2 haciaEsquina) siguiente, (Vector2 tramo, Vector2 haciaEsquina) anterior)>();
        for (var i = 0; i < huella.p.Length; i++)
        {
            var (a, v, fueraAnterior) = Lado(huella, (i + huella.p.Length - 1) % huella.p.Length);
            var (_, b, fuera) = Lado(huella, i);
            var prueba = v + (fueraAnterior - fuera) * 0.5f;
            if (Dentro(huella, prueba.x, prueba.y)) continue; // esquina entrante
            Vector2 llegada = (v - a).normalized, salida = (b - v).normalized;
            salientes.Add(((v + salida, -salida), (v - llegada, llegada)));
        }

        // Primero las que tienen un módulo al lado, que solo dejan una opción.
        var resultado = new List<(Vector2 tramo, Vector2 haciaEsquina)>();
        bool Libre(Vector2 tramo) => ModuloEn(e, tramo) == null && resultado.All(r => r.tramo != tramo);
        foreach (var (siguiente, anterior) in salientes.OrderBy(s => Libre(s.siguiente.tramo) && Libre(s.anterior.tramo)).ToArray())
        {
            if (Libre(siguiente.tramo)) resultado.Add(siguiente);
            else if (Libre(anterior.tramo)) resultado.Add(anterior);
            else Debug.LogWarning($"{e.nombre}: la esquina junto a {siguiente.tramo} no admite E2 y sus paredes se solapan.");
        }
        return resultado;
    }

    /// <summary>Coloca una cúpula y ajusta su planta a las medidas pedidas.</summary>
    static void Cubrir(Transform padre, string codigo, Vector2 centro, Vector2 medidas, float y)
    {
        var cupula = Colocar(padre, codigo, centro.x, y, centro.y);
        if (cupula == null) return;
        var renderers = cupula.GetComponentsInChildren<Renderer>();
        var limites = renderers[0].bounds;
        foreach (var r in renderers) limites.Encapsulate(r.bounds);
        cupula.transform.localScale = new Vector3(medidas.x / limites.size.x, 1f, medidas.y / limites.size.z);
    }

    /// <summary>
    /// Una cubierta por celda y los postes donde diga el layout: puestos en cada esquina, dos de la marquesina de
    /// las máquinas expendedoras caerían sobre el recorrido.
    /// </summary>
    static void GenerarMarquesinas(Layout layout)
    {
        var metal = UtilPrefabs.CargarMaterial("M_Metal");
        var medidas = new Vector3(LadoPoste, AltoPoste, LadoPoste);
        var marquesinas = Grupo("Marquesinas");
        foreach (var m in layout.marquesinas)
        {
            var grupo = Grupo(m.nombre, marquesinas);
            foreach (var celda in Celdas(m.huella)) Colocar(grupo, m.prefab, celda.x, 0f, celda.y);
            foreach (var p in m.postes.p)
            {
                var poste = UtilPrefabs.Pieza(grupo.gameObject, FormattableString.Invariant($"Poste ({p.x}, {p.z})"),
                    new Vector3(p.x, AltoPoste / 2f, p.z), medidas, metal);
                UtilPrefabs.Colision(poste, Vector3.zero, Vector3.one);
                poste.isStatic = true;
            }
        }
    }

    /// <summary>Muros invisibles por fuera del contorno, con la cara interior justo en él.</summary>
    static void GenerarMuros(Layout layout)
    {
        var muros = Grupo("Muros invisibles");
        foreach (var franja in Franjas(layout.contorno, GrosorMuro, false))
        {
            var muro = Grupo("Muro", muros).gameObject;
            muro.transform.localPosition = new Vector3(franja.center.x, 0f, franja.center.y);
            muro.layer = CapaSinRaycast;
            muro.isStatic = true;
            UtilPrefabs.Colision(muro, new Vector3(0f, AltoMuro / 2f, 0f), new Vector3(franja.width, AltoMuro, franja.height));
        }
    }

    // ------------------------------------------------------------ geometría (Vector2 = X, Z)

    static bool Dentro(Poligono poligono, float x, float z)
    {
        var dentro = false;
        var p = poligono.p;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            if (p[i].z > z != p[j].z > z && x < p[i].x + (z - p[i].z) * (p[j].x - p[i].x) / (p[j].z - p[i].z))
                dentro = !dentro;
        return dentro;
    }

    /// <summary>Centros de las celdas de 2 x 2 m del polígono.</summary>
    static IEnumerable<Vector2> Celdas(Poligono poligono)
    {
        for (var z = poligono.p.Min(p => p.z) + 1; z < poligono.p.Max(p => p.z); z += Modulo)
            for (var x = poligono.p.Min(p => p.x) + 1; x < poligono.p.Max(p => p.x); x += Modulo)
                if (Dentro(poligono, x, z)) yield return new Vector2(x, z);
    }

    /// <summary>Tramos de 2 m del perímetro, con su dirección hacia fuera.</summary>
    static IEnumerable<(Vector2 centro, Vector2 fuera)> Tramos(Poligono poligono)
    {
        for (var i = 0; i < poligono.p.Length; i++)
        {
            var (a, b, fuera) = Lado(poligono, i);
            var paso = (b - a).normalized * Modulo;
            var tramos = Mathf.RoundToInt((b - a).magnitude / Modulo);
            for (var k = 0; k < tramos; k++) yield return (a + paso * (k + 0.5f), fuera);
        }
    }

    static (Vector2 a, Vector2 b, Vector2 fuera) Lado(Poligono poligono, int i)
    {
        Punto p = poligono.p[i], q = poligono.p[(i + 1) % poligono.p.Length];
        Vector2 a = new(p.x, p.z), b = new(q.x, q.z), u = (b - a).normalized;
        var fuera = new Vector2(u.y, -u.x);
        var prueba = (a + b) / 2f + fuera;
        return (a, b, Dentro(poligono, prueba.x, prueba.y) ? -fuera : fuera);
    }

    /// <summary>Rotación en Y que lleva +Z a la dirección dada (0 = +Z, 90 = +X).</summary>
    static float Rotacion(Vector2 direccion)
        => Mathf.Repeat(Mathf.Round(Mathf.Atan2(direccion.x, direccion.y) * Mathf.Rad2Deg), 360f);

    /// <summary>
    /// Rectángulos que forman un anillo pegado al perímetro, por dentro o por fuera. En cada esquina, el lado
    /// paralelo a X se queda con el cuadrado común: no hay huecos ni solapes.
    /// </summary>
    static IEnumerable<Rect> Franjas(Poligono poligono, float grosor, bool porDentro)
    {
        for (var i = 0; i < poligono.p.Length; i++)
        {
            var (a, b, fuera) = Lado(poligono, i);
            var lado = porDentro ? -fuera : fuera;
            var u = (b - a).normalized;
            var enX = u.y == 0f;

            // Lo que se alarga (o recorta, si es negativo) un extremo, según hacia dónde gire el anillo en él.
            float Extremo(Vector2 v, Vector2 haciaFueraDelLado)
            {
                var prueba = v + (haciaFueraDelLado + lado) * 0.5f;
                var sigue = Dentro(poligono, prueba.x, prueba.y) == porDentro; // el anillo rodea la esquina
                return sigue ? (enX ? grosor : 0f) : (enX ? 0f : -grosor);
            }

            Vector2 p = a - u * Extremo(a, -u), q = b + u * Extremo(b, u) + lado * grosor;
            yield return Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
        }
    }

    // ------------------------------------------------------------ comprobaciones

    const float RadioCapsula = 0.3f, AltoCapsula = 1.8f;
    const float Escalon = 0.3f; // lo que un CharacterController sube sin saltar; el bordillo mide 0,15

    static Collider[] Choques(Vector2 p) => Physics.OverlapCapsule(
        new Vector3(p.x, Escalon + RadioCapsula, p.y), new Vector3(p.x, AltoCapsula - RadioCapsula, p.y),
        RadioCapsula, ~0, QueryTriggerInteraction.Ignore);

    /// <summary>Instancia de prefab a la que pertenece el collider o, si no la hay, su propio objeto.</summary>
    static GameObject Dueño(Collider c) => PrefabUtility.GetOutermostPrefabInstanceRoot(c) ?? c.gameObject;

    /// <summary>
    /// Dos pruebas: si la línea del trazado choca con algo y si, aun así, se puede llegar andando a cada punto
    /// rodeando el obstáculo (inundación cada 0,25 m, menor que el radio para no saltarse colliders finos).
    /// </summary>
    static void ComprobarRecorrido(Layout layout)
    {
        const float paso = 0.25f, alcance = 1.2f;
        var trazado = layout.recorrido.trazado.p.Select(p => new Vector2(p.x, p.z)).ToArray();

        var visitadas = new HashSet<Vector2Int> { Vector2Int.RoundToInt(trazado[0] / paso) };
        var cola = new Queue<Vector2Int>(visitadas);
        var fuga = false;
        while (cola.Count > 0)
        {
            var c = cola.Dequeue();
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var n = c + d;
                var p = (Vector2)n * paso;
                if (visitadas.Contains(n) || Choques(p).Length > 0) continue;
                if (!Dentro(layout.contorno, p.x, p.y)) { fuga = true; continue; }
                visitadas.Add(n);
                cola.Enqueue(n);
            }
        }
        if (fuga) Debug.LogError("Los muros invisibles dejan salir del contorno.");

        var inaccesibles = trazado.Where(t => !visitadas.Any(v => Vector2.Distance((Vector2)v * paso, t) <= alcance)).ToArray();
        if (inaccesibles.Length > 0)
            Debug.LogError($"No se llega andando a estos puntos del recorrido: {string.Join(", ", inaccesibles)}.");
        else
            Debug.Log($"Recorrido: se llega andando a sus {trazado.Length} puntos con una cápsula de {RadioCapsula} m de radio.");

        var obstaculos = new List<string>();
        for (var i = 0; i + 1 < trazado.Length; i++)
        {
            Vector2 a = trazado[i], b = trazado[i + 1];
            var muestras = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.05f);
            var nombres = Enumerable.Range(0, muestras + 1)
                .SelectMany(k => Choques(Vector2.Lerp(a, b, (float)k / muestras)))
                .Select(c => Dueño(c).name).Distinct().ToArray();
            if (nombres.Length > 0) obstaculos.Add($"{a} -> {b}: {string.Join(", ", nombres)}");
        }
        if (obstaculos.Count > 0)
            Debug.LogWarning($"La línea del recorrido toca piezas en {obstaculos.Count} tramos (hay que rodearlas):\n" +
                string.Join("\n", obstaculos));
        else
            Debug.Log("La línea del recorrido no toca ninguna pieza.");
    }

    /// <summary>Cruza cada torno en línea recta por el centro de su paso, a 0,5 m del pivote.</summary>
    static void ComprobarTornos()
    {
        var tornos = GameObject.Find("Entrada").transform.Cast<Transform>().Where(t => t.name.StartsWith("N5 ")).ToArray();
        foreach (var torno in tornos)
        {
            var nombres = Enumerable.Range(0, 61)
                .Select(k => torno.TransformPoint(new Vector3(0.5f, 0f, -1.5f + 0.05f * k)))
                .SelectMany(p => Choques(new Vector2(p.x, p.z))).Select(c => Dueño(c).name).Distinct().ToArray();
            if (nombres.Length > 0) Debug.LogError($"{torno.name} no se puede cruzar: {string.Join(", ", nombres)}.");
        }
        Debug.Log($"Tornos comprobados: {tornos.Length}.");
    }

    /// <summary>
    /// Avisa de colliders de piezas distintas que se meten más de 6 cm uno en otro (en las esquinas de barandilla
    /// son 5). No mira suelos ni muros, ni las piezas de las atracciones entre sí, que encajan a propósito.
    /// </summary>
    static void ComprobarSolapes()
    {
        const float tolerancia = 0.06f;
        var ignorados = new[] { "Suelos", "Muros invisibles", "Zonas" };
        var colliders = UnityEngine.Object.FindObjectsByType<Collider>()
            .Where(c => !ignorados.Contains(c.transform.root.name)).ToArray();
        var solapes = new SortedSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < colliders.Length; i++)
            for (var j = i + 1; j < colliders.Length; j++)
            {
                Collider a = colliders[i], b = colliders[j];
                if (!a.bounds.Intersects(b.bounds)) continue;
                GameObject da = Dueño(a), db = Dueño(b);
                if (da == db) continue;
                if (da.transform.root.name == "Interactivos" && db.transform.root.name == "Interactivos") continue;
                if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation,
                        b, b.transform.position, b.transform.rotation, out _, out var distancia) && distancia > tolerancia)
                    solapes.Add($"{da.name} con {db.name}: {distancia:0.00} m");
            }
        if (solapes.Count > 0)
            Debug.LogWarning($"Hay {solapes.Count} solapes entre piezas:\n{string.Join("\n", solapes)}");
        else
            Debug.Log("Sin solapes entre colliders de piezas distintas.");
    }
}
