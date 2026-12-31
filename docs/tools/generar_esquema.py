"""Genera docs/esquema.pdf a partir de docs/layout.json.

Uso:  python docs/tools/generar_esquema.py
Requiere PyMuPDF (pip install pymupdf).
"""
import json
import math
from pathlib import Path

import fitz

DOCS = Path(__file__).resolve().parents[1]
L = json.loads((DOCS / "layout.json").read_text(encoding="utf-8"))

W, H = 1191, 842                       # A3 apaisado, en puntos
PT_M = 72 / 25.4 * 2                   # escala 1:500
XMIN, XMAX, ZMIN, ZMAX = -74, 28, -18, 110
OX, OY = 40, 58                        # esquina superior izquierda del plano
PW, PH = (XMAX - XMIN) * PT_M, (ZMAX - ZMIN) * PT_M
SX = OX + PW + 34                      # columna lateral
SW = W - SX - 30
PIE = "Datos © colaboradores de OpenStreetMap (ODbL)"


def rgb(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


NEGRO, BLANCO, GRIS = rgb("1a1a1a"), rgb("ffffff"), rgb("777777")
SUELO = {"S1": rgb("f2c4cc"), "S2": rgb("e4e4e4"), "S3": rgb("c5dfae")}
AGUA, EDIF, EXT = rgb("8cc4ea"), rgb("d9b38c"), rgb("d0cbc4")
PLATAFORMA = rgb("b8b4ac")
ROJO, AZUL, NARANJA = rgb("c62828"), rgb("1f5fa8"), rgb("e07b00")
CATEGORIA = {"Suelos": rgb("5d6d7e"), "Edificios": rgb("8d4a1f"), "Entrada": rgb("6a1b9a"),
             "Mobiliario": rgb("2e6b2e"), "Interactivos": ROJO}
PREFAB = {p["codigo"]: p for p in L["prefabs"]}


def P(x, z):
    """Coordenadas Unity (X derecha, Z arriba) a puntos de página."""
    return fitz.Point(OX + (x - XMIN) * PT_M, OY + (ZMAX - z) * PT_M)


def R(x0, z0, x1, z1):
    return fitz.Rect(P(x0, z1), P(x1, z0))


def centro(loop):
    xs, zs = [p[0] for p in loop], [p[1] for p in loop]
    return (min(xs) + max(xs)) / 2, (min(zs) + max(zs)) / 2


# ---------------------------------------------------------------- texto

def texto(pg, x, y, s, t=8, color=NEGRO, bold=False):
    pg.insert_text((x, y), s, fontsize=t, fontname="hebo" if bold else "helv", color=color)


def ancho(s, t, bold=False):
    return fitz.get_text_length(s, fontname="hebo" if bold else "helv", fontsize=t)


class Rotulos:
    """Coloca etiquetas sobre el plano sin que se pisen entre sí."""

    def __init__(self, pg):
        self.pg = pg
        self.ocupado = []

    def reservar(self, rect):
        self.ocupado.append(fitz.Rect(rect))

    def poner(self, x, z, s, t=7, color=NEGRO, borde=None, bold=True, centrado=True):
        a = P(x, z)
        w, h = ancho(s, t, bold) + 5, t + 4
        marco = fitz.Rect(OX + 1, OY + 1, OX + PW - 1, OY + PH - 1)
        cand = [(0, 0)] if centrado else []
        for d in range(1, 14):
            r = d * 7
            for ang in (0, 180, 90, 270, 45, 135, 315, 225):
                cand.append((r * math.cos(math.radians(ang)) * 1.3, -r * math.sin(math.radians(ang))))
        for dx, dy in cand:
            c = fitz.Point(a.x + dx, a.y + dy)
            caja = fitz.Rect(c.x - w / 2, c.y - h / 2, c.x + w / 2, c.y + h / 2)
            if marco.contains(caja) and not any(caja.intersects(o) for o in self.ocupado):
                break
        else:
            raise RuntimeError(f"Sin hueco para la etiqueta {s!r} en ({x}, {z})")
        if abs(dx) > w / 2 + 2 or abs(dy) > h / 2 + 2:
            self.pg.draw_line(a, c, color=borde or GRIS, width=0.5)
            self.pg.draw_circle(a, 1.2, color=None, fill=borde or GRIS)
        self.pg.draw_rect(caja, color=borde, fill=BLANCO, width=0.8, fill_opacity=0.92)
        texto(self.pg, caja.x0 + 2.5, caja.y1 - 3, s, t, color, bold)
        self.reservar(caja + (-1, -1, 1, 1))


# ---------------------------------------------------------------- plano

def recortar(loop):
    """Recorta un polígono al marco del plano (Sutherland-Hodgman)."""
    for eje, lim, signo in ((0, XMIN, 1), (0, XMAX, -1), (1, ZMIN, 1), (1, ZMAX, -1)):
        salida = []
        for a, b in zip(loop, loop[1:] + loop[:1]):
            da, db = (a[eje] - lim) * signo, (b[eje] - lim) * signo
            if da >= 0:
                salida.append(a)
            if (da >= 0) != (db >= 0):
                t = da / (da - db)
                salida.append([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t])
        loop = salida
    return loop


def rotulo_edificio(e):
    return tuple(e["etiqueta"]) if "etiqueta" in e else centro(e["huella"][0])


def poligono(pg, loop, color=NEGRO, fill=None, width=0.6, **kw):
    loop = recortar(loop)
    sh = pg.new_shape()
    sh.draw_polyline([P(*p) for p in loop + [loop[0]]])
    sh.finish(color=color, fill=fill, width=width, closePath=True, **kw)
    sh.commit()


def areas(pg, huella, fill, color=None, width=0.5):
    for loop in huella:
        poligono(pg, loop, color=color, fill=fill, width=width)


def rejilla(pg):
    for x in range(XMIN, XMAX + 1, 2):
        pg.draw_line(P(x, ZMIN), P(x, ZMAX), color=NEGRO, width=0.6 if x % 10 == 0 else 0.25,
                     stroke_opacity=0.28 if x % 10 == 0 else 0.10)
        if x % 10 == 0:
            s = str(x)
            texto(pg, P(x, ZMIN).x - ancho(s, 6) / 2, OY + PH + 8, s, 6, GRIS)
    for z in range(ZMIN, ZMAX + 1, 2):
        pg.draw_line(P(XMIN, z), P(XMAX, z), color=NEGRO, width=0.6 if z % 10 == 0 else 0.25,
                     stroke_opacity=0.28 if z % 10 == 0 else 0.10)
        if z % 10 == 0:
            s = str(z)
            texto(pg, OX - 4 - ancho(s, 6), P(XMIN, z).y + 2, s, 6, GRIS)
    pg.draw_rect(fitz.Rect(OX, OY, OX + PW, OY + PH), color=NEGRO, width=0.8)
    texto(pg, OX + PW - 8, OY + PH + 16, "X (m)", 6, GRIS)
    texto(pg, OX - 24, OY - 4, "Z (m)", 6, GRIS)


def norte_y_escala(pg):
    # Vector norte en (X, Z) según la transformación del origen.
    nx, nz = -0.453, -0.891
    cx, cy = OX + 50, OY + PH - 82
    ux, uy = nx, -nz
    punta = fitz.Point(cx + ux * 22, cy + uy * 22)
    base = fitz.Point(cx - ux * 16, cy - uy * 16)
    pg.draw_circle((cx, cy), 32, color=GRIS, fill=BLANCO, width=0.6)
    pg.draw_line(base, punta, color=NEGRO, width=1.6)
    for s in (1, -1):
        ala = fitz.Point(punta.x - ux * 9 - uy * 5 * s, punta.y - uy * 9 + ux * 5 * s)
        pg.draw_line(punta, ala, color=NEGRO, width=1.6)
    texto(pg, cx + 8, cy - 5, "N", 13, bold=True)

    # Escala gráfica: 0-20 m.
    x0, y0, paso = OX + 22, OY + PH - 22, 5 * PT_M
    pg.draw_rect(fitz.Rect(x0 - 8, y0 - 14, x0 + 4 * paso + 14, y0 + 14), color=GRIS, fill=BLANCO, width=0.6)
    for i in range(4):
        pg.draw_rect(fitz.Rect(x0 + i * paso, y0 - 3, x0 + (i + 1) * paso, y0 + 2),
                     color=NEGRO, fill=NEGRO if i % 2 == 0 else BLANCO, width=0.5)
    for i in (0, 2, 4):
        s = f"{i * 5} m" if i == 4 else str(i * 5)
        texto(pg, x0 + i * paso - ancho(str(i * 5), 6) / 2, y0 + 10, s, 6)
    texto(pg, x0, y0 - 6, "Escala 1:500 (A3)", 6)


def simbolo(pg, m):
    c, p, k = P(m["x"], m["z"]), m["prefab"], PT_M
    vert = m.get("rot", 0) in (90, 270)
    col = CATEGORIA[PREFAB[p]["categoria"]]
    if p == "M1":
        pg.draw_circle(c, 0.5 * k, color=NEGRO, fill=rgb("ffd54f"), width=0.7)
    elif p == "M2":
        w, h = (0.35 * k, k) if vert else (k, 0.35 * k)
        pg.draw_rect(fitz.Rect(c.x - w, c.y - h, c.x + w, c.y + h), color=None, fill=rgb("6d4c41"))
    elif p == "M3":
        pg.draw_circle(c, 0.35 * k, color=None, fill=rgb("455a64"))
    elif p == "M4":
        pg.draw_rect(fitz.Rect(c.x - .55 * k, c.y - .55 * k, c.x + .55 * k, c.y + .55 * k),
                     color=rgb("6d4c41"), fill=rgb("66bb6a"), width=1)
    elif p == "M5":
        pg.draw_circle(c, 1.0 * k, color=col, fill=rgb("81c784"), width=0.6, fill_opacity=0.75)
    elif p in ("M6", "N3", "N4"):
        d = fitz.Point(0, k) if vert else fitz.Point(k, 0)
        pg.draw_line(c - d, c + d, color=col if p != "M6" else NEGRO, width=1.6 if p != "M6" else 1.0,
                     dashes="[3 2] 0" if p == "N4" else None)
    elif p == "N1":
        pg.draw_rect(fitz.Rect(c.x - .5 * k, c.y - .5 * k, c.x + .5 * k, c.y + .5 * k), color=None, fill=col)
    elif p == "N2":
        pg.draw_line(P(m["x"] - 2.5, m["z"]), P(m["x"] + 2.5, m["z"]), color=col, width=2.2)
    elif p == "M7":
        pg.draw_rect(fitz.Rect(c.x - .5 * k, c.y - .5 * k, c.x + .5 * k, c.y + .5 * k),
                     color=NEGRO, fill=rgb("00897b"), width=0.5)
    elif p == "N5":
        pg.draw_rect(fitz.Rect(c.x - .45 * k, c.y - .7 * k, c.x + .45 * k, c.y + .7 * k),
                     color=col, fill=BLANCO, width=1)


def edificios(pg):
    for e in L["edificios"]:
        for loop in e["huella"]:
            poligono(pg, loop, color=GRIS if e["exterior"] else rgb("5d3a1a"),
                     fill=EXT if e["exterior"] else EDIF, width=1.1)
        for m in e["modulos"]:
            vert = m["rot"] in (90, 270)
            d = fitz.Point(0, PT_M * .9) if vert else fitz.Point(PT_M * .9, 0)
            c = P(m["x"], m["z"])
            col = {"E3": NARANJA, "E4": rgb("00acc1"), "E5": rgb("3e2723"), "E6": AZUL}[m["prefab"]]
            pg.draw_line(c - d, c + d, color=col, width=3.2)
        if "cupula" in e:
            q = e["cupula"]
            c = P(q["x"], q["z"])
            pg.draw_circle(c, q["diametro"] / 2 * PT_M, color=rgb("5d3a1a"), fill=rgb("b98a5e"), width=1)
            pg.draw_circle(c, 1.5, color=None, fill=rgb("5d3a1a"))


def marcador_panel(pg, p):
    c = P(p["x"], p["z"])
    col = ROJO if p["obligatorio"] else NARANJA
    pg.draw_rect(fitz.Rect(c.x - 5, c.y - 5, c.x + 5, c.y + 5), color=NEGRO, fill=col, width=0.8)


def base(pg, atenuado=False, barandillas=True):
    """Dibuja el plano completo; devuelve el colocador de etiquetas."""
    poligono(pg, L["contorno"], color=None, fill=SUELO[L["suelos"]["base"]])
    for a in L["suelos"]["areas"]:
        areas(pg, a["huella"], SUELO[a["prefab"]], color=rgb("6b8f4e") if a.get("con_bordillo") else None, width=0.9)
    rejilla(pg)
    for i in L["interactivos"]:
        if i["id"] == "fuente":
            areas(pg, i["huella"], AGUA, color=AZUL, width=1)
        else:
            col = ROJO if i["obligatorio"] else NARANJA
            for loop in i["huella"]:
                poligono(pg, loop, color=col, fill=rgb("f6d5d5") if i["obligatorio"] else rgb("fbe4c4"), width=1.2)
    edificios(pg)
    for mq in L["marquesinas"]:
        poligono(pg, mq["huella"], color=rgb("8d4a1f"), fill=None, width=1, dashes="[4 2] 0")
        for x, z in mq["postes"]:
            pg.draw_rect(R(x - .2, z - .2, x + .2, z + .2), color=None, fill=rgb("8d4a1f"))
    for i in L["interactivos"]:
        if i["id"] == "fuente":
            for q in i["piezas"]:
                pg.draw_circle(P(q["x"], q["z"]), 3 if q["prefab"] == "I4" else 1.8, color=AZUL, fill=BLANCO, width=0.8)
        elif i["id"] == "lanzadera":
            t, ram = i["torre"], i["rampa"]
            areas(pg, i["plataforma"]["huella"], PLATAFORMA)
            poligono(pg, i["huella"][0], color=ROJO, width=1.2)
            pg.draw_rect(R(t["x"] - 3, t["z"] - 3, t["x"] + 3, t["z"] + 3), color=ROJO, width=1.2)
            pg.draw_rect(R(t["x"] - 2, t["z"] - 2, t["x"] + 2, t["z"] + 2), color=NEGRO, fill=ROJO, width=0.8)
            pg.draw_rect(R(ram["x"] - 1, ram["z"] - 1, ram["x"] + 1, ram["z"] + 1), color=NEGRO, fill=BLANCO, width=0.6)
            pg.draw_line(P(ram["x"] - 1, ram["z"] - 1), P(ram["x"] + 1, ram["z"]), color=NEGRO, width=0.5)
            pg.draw_line(P(ram["x"] - 1, ram["z"] + 1), P(ram["x"] + 1, ram["z"]), color=NEGRO, width=0.5)
        else:
            s1, s2, g = i["piezas"]
            for s in (s1, s2):
                pg.draw_rect(R(s["x"] - 1, s["z"] - 2, s["x"] + 1, s["z"] + 2), color=NEGRO, fill=NARANJA, width=0.8)
            pg.draw_rect(R(g["x"] - 5, g["z"] - 1, g["x"] + 5, g["z"] + 1), color=NEGRO, fill=rgb("ffcc80"), width=0.8)
    for m in L["mobiliario"] + L["entrada"]:
        if barandillas or m["prefab"] != "M6":
            simbolo(pg, m)
    poligono(pg, L["contorno"], color=NEGRO, width=2)
    for p in L["paneles"]:
        marcador_panel(pg, p)
    if atenuado:
        pg.draw_rect(fitz.Rect(OX, OY, OX + PW, OY + PH), color=None, fill=BLANCO, fill_opacity=0.45)
    norte_y_escala(pg)
    rot = Rotulos(pg)
    rot.reservar((OX + 14, OY + PH - 116, OX + 86, OY + PH - 48))
    rot.reservar((OX + 12, OY + PH - 38, OX + 162, OY + PH - 6))
    return rot


# ---------------------------------------------------------------- páginas

def pagina(doc, titulo, n):
    pg = doc.new_page(width=W, height=H)
    texto(pg, 30, 32, titulo, 17, bold=True)
    s = "Parque de Atracciones de Madrid · Sistemas Interactivos · Fase 1: esquema sobre plano"
    texto(pg, W - 30 - ancho(s, 9), 30, s, 9, GRIS)
    pg.draw_line((30, 40), (W - 30, 40), color=NEGRO, width=1)
    texto(pg, 30, H - 14, PIE, 8, GRIS)
    s = f"{n} / 6"
    texto(pg, W - 30 - ancho(s, 8), H - 14, s, 8, GRIS)
    return pg


def parrafo(pg, y, s, t=9, x=SX, w=SW, bold=False, color=NEGRO):
    linea = ""
    for palabra in s.split():
        prueba = f"{linea} {palabra}".strip()
        if linea and ancho(prueba, t, bold) > w:
            texto(pg, x, y, linea, t, color, bold)
            y, linea = y + t * 1.35, palabra
        else:
            linea = prueba
    texto(pg, x, y, linea, t, color, bold)
    return y + t * 1.35


def titulo_lateral(pg, y, s):
    texto(pg, SX, y, s, 12, bold=True)
    pg.draw_line((SX, y + 4), (SX + SW, y + 4), color=GRIS, width=0.5)
    return y + 20


def leyenda(pg, y, items):
    for tipo, color, s in items:
        r = fitz.Rect(SX, y - 8, SX + 16, y + 2)
        if tipo == "area":
            pg.draw_rect(r, color=NEGRO, fill=color, width=0.5)
        elif tipo == "linea":
            pg.draw_line((r.x0, y - 3), (r.x1, y - 3), color=color, width=3)
        elif tipo == "punto":
            pg.draw_circle((SX + 8, y - 3), 4, color=NEGRO, fill=color, width=0.6)
        texto(pg, SX + 24, y, s, 9)
        y += 16
    return y


def rotular_edificios(rot, exteriores=True):
    for e in L["edificios"]:
        if e["id"].startswith(("taquilla", "caseta", "cabina")) or (e["exterior"] and not exteriores):
            continue
        rot.poner(*rotulo_edificio(e), e["nombre"], 7, bold=False)


def p_plano(doc):
    pg = pagina(doc, "1 · Plano general", 1)
    rot = base(pg)
    rotular_edificios(rot)
    rot.poner(-4, -12, "Taquillas", 7, bold=False)
    for i in L["interactivos"]:
        rot.poner(*centro(i["huella"][0]), i["nombre"], 8)
    rot.poner(1, 18, "Avenida", 9)
    rot.poner(0, -1, "Tornos", 7)
    y = titulo_lateral(pg, 70, "Autores")
    for nombre in L["meta"]["autores"]:
        y = parrafo(pg, y, nombre, 10)
    y = titulo_lateral(pg, y + 14, "Datos del espacio")
    o = L["meta"]["origen"]
    for s in (f"Escala Unity: {L['meta']['unidad']}. Módulo base: {L['meta']['modulo_m']} x {L['meta']['modulo_m']} m.",
              f"Origen (0, 0): {o['descripcion']} (lat {o['lat']}, lon {o['lon']}).",
              L["meta"]["transformacion"] + " (e, n: metros al este y al norte del origen).",
              f"Superficie dentro del contorno: {superficie():,.0f} m².".replace(",", "."),
              "Rejilla fina de 2 m; línea marcada cada 10 m. +Z hacia arriba."):
        y = parrafo(pg, y, s) + 4
    y = titulo_lateral(pg, y + 14, "Leyenda")
    leyenda(pg, y, [
        ("area", SUELO["S1"], "Adoquín rosa"), ("area", SUELO["S2"], "Adoquín gris"), ("area", SUELO["S3"], "Césped"),
        ("area", AGUA, "Agua (fuente)"), ("area", EDIF, "Edificio"), ("area", EXT, "Edificio exterior (telón de fondo)"),
        ("area", rgb("f6d5d5"), "Atracción interactiva"), ("area", rgb("fbe4c4"), "Atracción opcional"),
        ("area", PLATAFORMA, "Plataforma de La Lanzadera"),
        ("linea", NEGRO, "Contorno de la zona"), ("punto", rgb("81c784"), "Árbol"), ("punto", rgb("ffd54f"), "Farola"),
        ("area", rgb("6d4c41"), "Banco"), ("punto", rgb("455a64"), "Papelera"), ("area", rgb("66bb6a"), "Jardinera"),
        ("area", ROJO, "Panel de control"), ("area", rgb("00897b"), "Máquina expendedora"),
        ("linea", rgb("3e2723"), "Puerta"), ("linea", AZUL, "Ventana"), ("linea", rgb("00acc1"), "Pared acristalada"),
        ("linea", NARANJA, "Pared con hueco (ventanilla)"), ("linea", CATEGORIA["Entrada"], "Verja, arco y tornos"),
        ("linea", NEGRO, "Barandilla (línea fina en el plano)"), ("linea", rgb("8d4a1f"), "Marquesina (discontinua) y sus postes"),
    ])


def superficie():
    c = L["contorno"]
    return abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(c, c[1:] + c[:1]))) / 2


def p_zonas(doc):
    pg = pagina(doc, "2 · Zonificación y accesos", 2)
    rot = base(pg, atenuado=True, barandillas=False)
    colores = [rgb("8e24aa"), rgb("e53935"), rgb("fb8c00"), rgb("1e88e5"), rgb("43a047")]
    ancla = {"fuente": (17, 78), "acceso": (5, 2)}
    for n, (z, col) in enumerate(zip(L["zonas"], colores)):
        (x0, x1), (z0, z1) = z["x"], z["z"]
        sh = pg.new_shape()
        # Zona recortada al contorno, celda a celda.
        for x in range(x0, x1, 2):
            for zz in range(z0, z1, 2):
                if dentro(x + 1, zz + 1):
                    sh.draw_rect(R(x, zz, x + 2, zz + 2))
        sh.finish(color=None, fill=col, fill_opacity=0.28)
        sh.commit()
        rot.poner(*ancla.get(z["id"], ((x0 + x1) / 2, (z0 + z1) / 2)), f"{n + 1}. {z['nombre']}", 10, borde=col)
    for a in L["accesos"]:
        tip = P(a["x"], a["z"])
        pg.draw_line(tip + (0, 24), tip + (0, 4), color=NEGRO, width=2.5)
        pg.draw_line(tip + (-5, 10), tip + (0, 2), color=NEGRO, width=2.5)
        pg.draw_line(tip + (5, 10), tip + (0, 2), color=NEGRO, width=2.5)
        rot.reservar((tip.x - 6, tip.y, tip.x + 6, tip.y + 26))
    for a in L["accesos"]:
        pg.draw_line(P(-19, a["z"]), P(a["x"] - 2, a["z"]), color=NEGRO, width=0.6, dashes="[3 2] 0")
        rot.poner(-19, a["z"], a["nombre"], 8, borde=NEGRO)
    y = titulo_lateral(pg, 70, "Zonas")
    for n, (z, col) in enumerate(zip(L["zonas"], colores)):
        (x0, x1), (z0, z1) = z["x"], z["z"]
        m2 = sum(4 for x in range(x0, x1, 2) for zz in range(z0, z1, 2) if dentro(x + 1, zz + 1))
        pg.draw_rect(fitz.Rect(SX, y - 8, SX + 16, y + 2), color=NEGRO, fill=col, fill_opacity=0.5, width=0.5)
        texto(pg, SX + 24, y, f"{n + 1}. {z['nombre']}", 10, bold=True)
        texto(pg, SX + 140, y, f"X [{x0}, {x1}]   Z [{z0}, {z1}]", 9)
        texto(pg, SX + 300, y, f"{m2} m²", 9)
        y += 20
    y = titulo_lateral(pg, y + 14, "Accesos")
    y = parrafo(pg, y, "Entrada principal en el borde sur (Z = -14), entre las taquillas.") + 4
    parrafo(pg, y, "Control de tornos bajo la marquesina, en el origen: cuatro tornos y una puerta de verja "
                   "accesible; el resto del frente se cierra con verja.")


def dentro(x, z):
    return en_loop(x, z, L["contorno"])


def en_loop(x, z, P_):
    c = False
    for (x1, z1), (x2, z2) in zip(P_, P_[1:] + P_[:1]):
        if (z1 > z) != (z2 > z) and x < x1 + (z - z1) * (x2 - x1) / (z2 - z1):
            c = not c
    return c


def p_recorrido(doc):
    pg = pagina(doc, "3 · Recorrido principal", 3)
    rot = base(pg, atenuado=True)
    tr = L["recorrido"]["trazado"]
    largo = 0
    for a, b in zip(tr, tr[1:]):
        pa, pb = P(*a), P(*b)
        d = math.dist(a, b)
        largo += d
        pg.draw_line(pa, pb, color=AZUL, width=2.6, lineCap=1)
        if d >= 6:
            u = (pb - pa) / abs(pb - pa)
            n = fitz.Point(-u.y, u.x)
            m = pa + (pb - pa) * 0.55
            pg.draw_polyline([m - u * 7 + n * 4.5, m, m - u * 7 - n * 4.5], color=AZUL, width=1.8)
    paradas = L["recorrido"]["paradas"]
    for s in paradas:
        c = P(s["x"], s["z"])
        pg.draw_circle(c, 8, color=BLANCO, fill=AZUL, width=1.2)
        texto(pg, c.x - ancho(str(s["n"]), 9, True) / 2, c.y + 3.2, str(s["n"]), 9, BLANCO, True)
        rot.reservar((c.x - 9, c.y - 9, c.x + 9, c.y + 9))
    for s in paradas:
        rot.poner(s["x"], s["z"], s["nombre"], 9, borde=AZUL, centrado=False)
    y = titulo_lateral(pg, 70, "Paradas, en orden")
    for s in paradas:
        y = parrafo(pg, y, f"{s['n']}. {s['nombre']}   (X {s['x']}, Z {s['z']})", 10) + 4
    y = titulo_lateral(pg, y + 14, "Longitud")
    parrafo(pg, y, f"Unos {largo:.0f} m de principio a fin. El trazado queda dentro del contorno y rodea "
                   "edificios, atracciones y agua.")


def p_interactivos(doc):
    pg = pagina(doc, "4 · Interactivos y puntos de interés", 4)
    rot = base(pg, atenuado=True)
    inter = {i["id"]: i for i in L["interactivos"]}
    for p in L["paneles"]:
        marcador_panel(pg, p)
        c = P(p["x"], p["z"])
        rot.reservar((c.x - 6, c.y - 6, c.x + 6, c.y + 6))
    for p in L["paneles"]:
        i = inter[p["controla"]]
        col = ROJO if p["obligatorio"] else NARANJA
        destino = centro(i["huella"][0])
        pg.draw_line(P(p["x"], p["z"]), P(*destino), color=col, width=1, dashes="[3 2] 0")
        rot.poner(*destino, i["nombre"] + ("" if i["obligatorio"] else " (opcional)"), 9, borde=col)
        rot.poner(p["x"], p["z"], "Panel", 7, borde=col, centrado=False)
    letras = "ABCDEFGH"
    for letra, q in zip(letras, L["puntos_interes"]):
        c = P(q["x"], q["z"])
        pg.draw_circle(c, 7, color=BLANCO, fill=rgb("37474f"), width=1)
        texto(pg, c.x - ancho(letra, 8, True) / 2, c.y + 2.8, letra, 8, BLANCO, True)
        rot.reservar((c.x - 8, c.y - 8, c.x + 8, c.y + 8))
    y = titulo_lateral(pg, 70, "Interactivos")
    detalle = {
        "lanzadera": f"Obligatorio. Caída de {inter['lanzadera']['altura_caida_m']} m: la góndola sube por la torre "
                     f"(de {inter['lanzadera']['cota_inferior_m']} a {inter['lanzadera']['cota_superior_m']} m) y cae. Se acciona desde un panel situado fuera de la barandilla, con la torre a la vista.",
        "fuente": "Obligatorio. Surtidor central y surtidores lineales sobre el estanque; se acciona desde un "
                  "panel en su extremo sur, al final de la avenida.",
        "top_spin": "Opcional (solo si da tiempo). Góndola que gira entre dos soportes, con panel propio.",
    }
    for i in L["interactivos"]:
        y = parrafo(pg, y, i["nombre"], 10, bold=True, color=ROJO if i["obligatorio"] else NARANJA)
        y = parrafo(pg, y, detalle[i["id"]]) + 8
    y = titulo_lateral(pg, y + 10, "Puntos de interés (sin interacción)")
    for letra, q in zip(letras, L["puntos_interes"]):
        y = parrafo(pg, y, f"{letra}. {q['nombre']}", 10) + 3


def anclas_prefabs():
    """Puntos del plano donde se rotula el código de cada prefab."""
    a = []
    a += [("S1", 1, 41), ("S1", -3, 55), ("S2", -7, 41), ("S2", -35, 69), ("S2", -37, 87), ("S3", -31, 45),
          ("S3", -9, 93), ("S4", -10, 99)]
    ed = {e["id"]: e for e in L["edificios"]}
    for e in L["edificios"]:
        a += [(m["prefab"], m["x"], m["z"]) for m in e["modulos"]]
    tienda = ed["tienda"]["huella"][0]
    a += [("E1", tienda[0][0] + 3, min(p[1] for p in tienda)), ("E2", *min(tienda, key=lambda p: (p[0], p[1])))]
    a += [("E1", -37, 57), ("E2", -44, 106)]
    for e in L["edificios"]:
        if "cubierta" in e:
            a.append((e["cubierta"], *rotulo_edificio(e)))
        if "cupula" in e:
            a.append((e["cupula"]["prefab"], e["cupula"]["x"], e["cupula"]["z"] - e["cupula"]["diametro"] / 4))
    a += [("E9", *centro(mq["huella"])) for mq in L["marquesinas"]]
    a += [(e["prefab_base"], *centro(e["huella"][0])) for e in L["edificios"] if "prefab_base" in e]
    # Entrada y mobiliario: una etiqueta por prefab y zona.
    vistos = set()
    for m in L["entrada"] + L["mobiliario"]:
        zona = next((z["id"] for z in L["zonas"]
                     if z["x"][0] <= m["x"] <= z["x"][1] and z["z"][0] <= m["z"] <= z["z"][1]), None)
        if (m["prefab"], zona) not in vistos:
            vistos.add((m["prefab"], zona))
            a.append((m["prefab"], m["x"], m["z"]))
    for i in L["interactivos"]:
        if i["id"] == "lanzadera":
            a += [(i[k]["prefab"], i[k]["x"] + dx, i[k]["z"]) for k, dx in (("torre", -2), ("gondola", 3), ("rampa", 0))]
            a.append((i["plataforma"]["prefab"], -61, 101))
        else:
            a += [(q["prefab"], q["x"], q["z"]) for q in i["piezas"][:3]]
    a += [(p["prefab"], p["x"], p["z"]) for p in L["paneles"]]
    return a


def p_prefabs(doc):
    pg = pagina(doc, "5 · Prefabs", 5)
    rot = base(pg)
    anclas = anclas_prefabs()
    faltan = set(PREFAB) - {c for c, _, _ in anclas}
    if faltan:
        raise RuntimeError(f"Prefabs sin etiqueta en el plano: {sorted(faltan)}")
    for cod, x, z in anclas:
        col = CATEGORIA[PREFAB[cod]["categoria"]]
        rot.poner(x, z, cod, 6.5, color=col, borde=col)

    y, cat = 62, None
    cols = (SX, SX + 34, SX + 250, SX + 360)
    texto(pg, cols[0], y, "Código", 8.5, bold=True)
    texto(pg, cols[1] + 8, y, "Prefab", 8.5, bold=True)
    texto(pg, cols[2], y, "Planta (m)", 8.5, bold=True)
    texto(pg, cols[3], y, "Altura (m)", 8.5, bold=True)
    y += 6
    for p in L["prefabs"]:
        if p["categoria"] != cat:
            cat = p["categoria"]
            pg.draw_rect(fitz.Rect(SX - 3, y, SX + SW, y + 15), color=None, fill=CATEGORIA[cat])
            texto(pg, SX + 2, y + 10.5, cat, 8.5, BLANCO, True)
            y += 15
        texto(pg, cols[0] + 4, y + 11, p["codigo"], 8.5, CATEGORIA[cat], True)
        texto(pg, cols[1] + 8, y + 11, p["nombre"], 8.5)
        texto(pg, cols[2], y + 11, p["medida_m"], 8.5)
        texto(pg, cols[3], y + 11, f"{p['altura_m']:g}".replace(".", ","), 8.5)
        pg.draw_line((SX - 3, y + 15), (SX + SW, y + 15), color=GRIS, width=0.3)
        y += 15
    parrafo(pg, y + 16, "Cada código se rotula al menos una vez; los elementos repetidos, una vez por zona. "
                        "Todos los prefabs estructurales son propios. "
                        "Las alturas son de cada pieza, propuestas para la escena.", 8.5)


def p_enlaces(doc):
    pg = pagina(doc, "6 · Entrega", 6)
    for y, titulo, url, nota in ((150, "Build WebGL (Unity Play)", L["meta"]["enlaces"]["build"], "Enlace a la build publicada"),
                                 (330, "Repositorio", L["meta"]["enlaces"]["repositorio"], "Enlace al repositorio del proyecto")):
        texto(pg, 150, y, titulo, 20, bold=True)
        caja = fitz.Rect(150, y + 20, W - 150, y + 80)
        pg.draw_rect(caja, color=NEGRO, width=1, dashes=None if url else "[6 4] 0")
        if url:
            texto(pg, caja.x0 + 16, caja.y0 + 36, url, 14, AZUL)
            pg.insert_link({"kind": fitz.LINK_URI, "from": caja, "uri": url})
        else:
            texto(pg, caja.x0 + 16, caja.y0 + 35, f"{nota}: pendiente", 12, GRIS)


def comprobar_plataforma():
    """La plataforma no sale de la huella, no pisa la torre y toca el borde alto de la rampa."""
    lz = next(i for i in L["interactivos"] if i["id"] == "lanzadera")
    t, ram, losas = lz["torre"], lz["rampa"], lz["plataforma"]["huella"]
    celdas = [(x + 1, z + 1) for x in range(XMIN, XMAX, 2) for z in range(ZMIN, ZMAX, 2)
              if any(en_loop(x + 1, z + 1, q) for q in losas)]
    for x, z in celdas:
        if not any(en_loop(x, z, q) for q in lz["huella"]):
            raise RuntimeError(f"La plataforma sale de la huella en ({x}, {z})")
        if abs(x - t["x"]) < 3 and abs(z - t["z"]) < 3:
            raise RuntimeError(f"La plataforma atraviesa la torre en ({x}, {z})")
    a = math.radians(ram["rot"])            # la rampa baja hacia su +Z local
    alto = (round(ram["x"] - 2 * math.sin(a)), round(ram["z"] - 2 * math.cos(a)))
    if alto not in celdas or (ram["x"], ram["z"]) in celdas:
        raise RuntimeError("La rampa no conecta con la plataforma")


def comprobar_accesos():
    """Recorre a pie la zona desde el acceso (celdas de 0,5 m) y verifica los cierres."""
    paso = 0.5
    celda = lambda x, z: (math.floor(x / paso), math.floor(z / paso))
    muros = set()

    def bloquear(x0, x1, z0, z1):
        a, b = celda(x0, z0), celda(x1 - 1e-6, z1 - 1e-6)
        muros.update((i, j) for i in range(a[0], b[0] + 1) for j in range(a[1], b[1] + 1))

    for m in L["mobiliario"] + L["entrada"]:
        x, z, vert = m["x"], m["z"], m["rot"] in (90, 270)
        if m["prefab"] in ("M6", "N3"):
            dx, dz = (0, 1) if vert else (1, 0)
            bloquear(x - dx - .25, x + dx + .25, z - dz - .25, z + dz + .25)
        elif m["prefab"] == "N1":
            bloquear(x - .5, x + .5, z - .5, z + .5)
    solidos = [e["huella"] for e in L["edificios"]]
    solidos += [i["huella"] for i in L["interactivos"] if i["id"] == "fuente"]

    def libre(c):
        x, z = (c[0] + .5) * paso, (c[1] + .5) * paso
        return c not in muros and dentro(x, z) and not any(en_loop(x, z, q) for h in solidos for q in h)

    inicio = L["recorrido"]["paradas"][0]
    vistas = {celda(inicio["x"], inicio["z"])}
    cola = list(vistas)
    while cola:
        i, j = cola.pop()
        for c in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
            if c not in vistas and libre(c):
                vistas.add(c)
                cola.append(c)
    for q in L["recorrido"]["paradas"] + L["paneles"]:
        if celda(q["x"], q["z"]) not in vistas:
            raise RuntimeError(f"No se llega a pie a {q.get('nombre', q.get('id'))}")
    for i in L["interactivos"]:
        if i["id"] == "fuente":
            continue
        for q in i.get("piezas", [i.get("gondola")]):
            if celda(q["x"], q["z"]) in vistas:
                raise RuntimeError(f"Se llega a pie a {q['prefab']} de {i['nombre']}")
    tr = L["recorrido"]["trazado"]
    for a, b in zip(tr, tr[1:]):
        for k in range(401):
            x, z = (a[0] + (b[0] - a[0]) * k / 400, a[1] + (b[1] - a[1]) * k / 400)
            if not libre(celda(x, z)):
                raise RuntimeError(f"El recorrido atraviesa un obstáculo en ({x:.1f}, {z:.1f})")


def main():
    comprobar_accesos()
    comprobar_plataforma()
    doc = fitz.open()
    for f in (p_plano, p_zonas, p_recorrido, p_interactivos, p_prefabs, p_enlaces):
        f(doc)
    doc.set_metadata({"title": "Esquema sobre plano: Parque de Atracciones de Madrid"})
    salida = DOCS / "esquema.pdf"
    doc.save(salida, garbage=4, deflate=True)
    print("Generado", salida)


if __name__ == "__main__":
    main()
