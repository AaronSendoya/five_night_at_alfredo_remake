"""
Oficina (cuarto de seguridad) - pixel art v01, 704 x 407, píxel cuadrado.

Fuente maestra editable: cada elemento se dibuja a mano con primitivas (rectángulos, líneas,
polígonos, patrones) colocadas sobre las coordenadas de registro (§ REGISTRO), con una paleta
cerrada. No se usa la imagen original como fuente de píxeles: solo como referencia de posiciones.

Ejecutar desde ArtePiloto/Oficina:  python 03_master/oficina_px_master.py
Genera: 03_master/capas/*.png, 03_master/oficina_px_v01.ora, 04_export/sp_fondo_oficina_px_v01.png
"""
import os, sys, json, random, zipfile, io, struct, zlib

W, H = 704, 407
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)

# ----------------------------------------------------------------------------------------------
# PALETA (37 principales + 8 acentos)
# ----------------------------------------------------------------------------------------------
PAL = {
    # vacío
    'K0': (7, 9, 9), 'K1': (13, 16, 16),
    # metal de pared (gris pizarra verdoso)
    'W0': (20, 26, 26), 'W1': (31, 39, 39), 'W2': (42, 52, 51), 'W3': (56, 67, 65), 'W4': (74, 87, 83), 'W5': (96, 110, 104),
    # baldosa
    'F0': (37, 42, 39), 'F1': (55, 61, 56), 'F2': (69, 76, 69), 'F3': (84, 92, 83), 'F4': (101, 109, 98),
    # suciedad
    'D1': (50, 51, 42), 'D2': (63, 62, 50),
    # metal de muebles (azul grisáceo)
    'M0': (24, 30, 34), 'M1': (42, 51, 57), 'M2': (58, 70, 76), 'M3': (78, 92, 97), 'M4': (102, 117, 120),
    # plástico de CRT
    'C1': (62, 64, 60), 'C2': (86, 88, 82), 'C3': (112, 114, 106),
    # cristal de pantalla
    'G0': (14, 20, 26), 'G1': (32, 48, 60), 'G2': (64, 88, 104), 'G3': (126, 150, 164), 'G4': (196, 210, 214),
    # papel / almohada
    'P1': (128, 126, 112), 'P2': (170, 166, 148), 'P3': (204, 200, 182),
    # manta
    'B0': (36, 34, 26), 'B1': (52, 49, 36), 'B2': (68, 64, 47), 'B3': (86, 80, 58),
    # marrón (taza, café)
    'R1': (88, 66, 48), 'R2': (124, 96, 70),
}
ACCENT = {
    'RED': (146, 38, 34), 'YEL': (190, 154, 46), 'CYA': (86, 176, 196), 'GRN': (96, 168, 82),
    'MAG': (168, 72, 150), 'BLU': (58, 104, 186), 'LED': (110, 236, 130), 'WRM': (222, 178, 104),
}
ALL = dict(PAL); ALL.update(ACCENT)

# Rampa para la capa de sombras: cada color baja un tono dentro de su material.
RAMP_DOWN = {
    'F4': 'F3', 'F3': 'F2', 'F2': 'F1', 'F1': 'F0', 'F0': 'K1', 'D2': 'D1', 'D1': 'F0',
    'W5': 'W4', 'W4': 'W3', 'W3': 'W2', 'W2': 'W1', 'W1': 'W0', 'W0': 'K1',
    'M4': 'M3', 'M3': 'M2', 'M2': 'M1', 'M1': 'M0', 'M0': 'K1',
    'B3': 'B2', 'B2': 'B1', 'B1': 'B0', 'B0': 'K1', 'P3': 'P2', 'P2': 'P1', 'P1': 'C1',
    'C3': 'C2', 'C2': 'C1', 'C1': 'W1', 'K1': 'K0', 'K0': 'K0',
}

# ----------------------------------------------------------------------------------------------
# REGISTRO (coordenadas en píxeles lógicos 704x407; ver 01_registro/registro_oficina.json)
# Conversión: nx = (x_GM + 129) / 4.348 ; ny = (y_GM + 119) / 4.348 ; px img: nx = px/4, ny = py*407/1536
# ----------------------------------------------------------------------------------------------
TILE_X = [39, 70, 105, 140, 176, 211, 246, 281, 316, 351, 387, 422, 457, 492, 527, 563, 598, 633, 669]
TILE_Y = [149, 186, 223, 260, 298, 335, 373]
WALL_SEAMS = [104, 175, 246, 316, 386, 456, 527, 598]
DOORS = [  # (marco x0, x1, hueco x0, x1)  · hueco: GameSceneBuilder centro 941,7 / 2470,5 GM, ancho 240 GM
    (212, 282, 219, 275),
    (563, 633, 570, 626),
]
DOOR_TOP, DOOR_FRAME_TOP, DOOR_BOTTOM = 61, 53, 149   # ShutterTopGm 144,7 -> 60,6 ; umbral 524,7 -> 148,0
SCREENS = {   # rectángulos exactos de sp_pantallas_apagadas convertidos
    'mon1': (373, 121, 400, 143), 'mon2': (412, 91, 432, 106), 'mon3': (409, 120, 436, 142),
    'mon4': (445, 102, 466, 117), 'mon5': (445, 129, 465, 145),
}
MON6 = [(475, 128), (491, 135), (491, 156), (475, 149)]   # paralelogramo (pantalla girada)


class Layer:
    def __init__(self, name):
        self.name = name
        self.px = [[None] * W for _ in range(H)]

    def set(self, x, y, c):
        if 0 <= x < W and 0 <= y < H:
            self.px[y][x] = c

    def get(self, x, y):
        return self.px[y][x] if 0 <= x < W and 0 <= y < H else None

    def rect(self, x0, y0, x1, y1, c):          # [x0, x1) x [y0, y1)
        for y in range(max(0, y0), min(H, y1)):
            row = self.px[y]
            for x in range(max(0, x0), min(W, x1)):
                row[x] = c

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y + 1, c)

    def vline(self, x, y0, y1, c):
        self.rect(x, y0, x + 1, y1, c)

    def box(self, x0, y0, x1, y1, c):           # contorno de 1 px
        self.hline(x0, x1, y0, c); self.hline(x0, x1, y1 - 1, c)
        self.vline(x0, y0, y1, c); self.vline(x1 - 1, y0, y1, c)

    def dither(self, x0, y0, x1, y1, a, b, phase=0):
        for y in range(max(0, y0), min(H, y1)):
            for x in range(max(0, x0), min(W, x1)):
                self.px[y][x] = a if (x + y + phase) % 2 == 0 else b

    def line(self, x0, y0, x1, y1, c):
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            self.set(x0, y0, c)
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy: err += dy; x0 += sx
            if e2 <= dx: err += dx; y0 += sy

    def poly(self, pts, c):
        ys = [p[1] for p in pts]
        for y in range(min(ys), max(ys) + 1):
            xs = []
            n = len(pts)
            for i in range(n):
                (xa, ya), (xb, yb) = pts[i], pts[(i + 1) % n]
                if (ya <= y < yb) or (yb <= y < ya):
                    xs.append(xa + (y - ya) * (xb - xa) / (yb - ya))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                for x in range(int(round(xs[i])), int(round(xs[i + 1])) + 1):
                    self.set(x, y, c)

    def ellipse(self, cx, cy, rx, ry, c):
        for y in range(int(cy - ry), int(cy + ry) + 1):
            for x in range(int(cx - rx), int(cx + rx) + 1):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    self.set(x, y, c)

    def pattern(self, x, y, rows, cmap):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch in cmap:
                    self.set(x + i, y + j, cmap[ch])


# ----------------------------------------------------------------------------------------------
# CAPA 1: paredes y estructura
# ----------------------------------------------------------------------------------------------
def capa_estructura():
    L = Layer('01_paredes_estructura')
    L.rect(0, 0, W, H, 'K0')
    # Coronación de los muros (vista superior del muro perimetral)
    L.rect(28, 28, 678, 385, 'W1')
    L.box(28, 28, 678, 385, 'W2')
    L.hline(29, 677, 29, 'W3'); L.vline(29, 29, 384, 'W3')
    L.box(38, 37, 670, 373, 'W0')
    # Paramento del muro norte
    L.rect(39, 38, 669, 149, 'W2')
    L.rect(39, 38, 669, 41, 'W0')                  # sombra bajo la coronación
    L.dither(39, 41, 669, 43, 'W1', 'W0')
    L.dither(39, 43, 669, 47, 'W2', 'W1')
    # Paneles con bisel interior y remaches
    edges = [39] + WALL_SEAMS + [669]
    for i in range(len(edges) - 1):
        a, b = edges[i], edges[i + 1]
        if i > 0:
            L.vline(a, 41, 137, 'W0'); L.vline(a + 1, 41, 137, 'W3')
        x0, x1 = a + 5, b - 4
        L.hline(x0, x1, 52, 'W1'); L.vline(x0, 52, 131, 'W1')
        L.hline(x0 + 1, x1, 53, 'W3'); L.vline(x0 + 1, 53, 131, 'W3')
        L.hline(x0, x1 + 1, 131, 'W3'); L.vline(x1, 52, 132, 'W3')
        L.hline(x0 + 1, x1, 130, 'W1'); L.vline(x1 - 1, 53, 131, 'W1')
        for rx in (a + 3, b - 3):
            for ry in (47, 134):
                L.set(rx, ry, 'W4'); L.set(rx, ry + 1, 'W0')
    # Zócalo metálico
    L.hline(39, 669, 137, 'W0')
    L.hline(39, 669, 138, 'W4')
    L.rect(39, 139, 669, 146, 'W3')
    L.dither(39, 144, 669, 146, 'W3', 'W2')
    L.hline(39, 669, 146, 'W1'); L.hline(39, 669, 147, 'W1'); L.hline(39, 669, 148, 'W0')
    for x in range(44, 669, 18):
        L.set(x, 141, 'W4'); L.set(x, 142, 'W1')
    # Puertas: marco metálico y hueco
    for fx0, fx1, hx0, hx1 in DOORS:
        L.rect(fx0, DOOR_FRAME_TOP, fx1, DOOR_BOTTOM, 'W3')
        L.box(fx0, DOOR_FRAME_TOP, fx1, DOOR_BOTTOM + 1, 'W0')
        L.vline(fx0 + 1, DOOR_FRAME_TOP + 1, DOOR_BOTTOM, 'W5'); L.hline(fx0 + 1, fx1 - 1, DOOR_FRAME_TOP + 1, 'W5')
        L.vline(fx1 - 2, DOOR_FRAME_TOP + 2, DOOR_BOTTOM, 'W2')
        L.vline(fx0 + 3, DOOR_FRAME_TOP + 4, DOOR_BOTTOM, 'W2'); L.vline(fx1 - 4, DOOR_FRAME_TOP + 4, DOOR_BOTTOM, 'W4')
        L.hline(fx0 + 3, fx1 - 3, DOOR_FRAME_TOP + 4, 'W2')
        L.rect(hx0 - 1, DOOR_TOP - 1, hx1 + 1, DOOR_BOTTOM, 'W0')
        L.rect(hx0, DOOR_TOP, hx1, DOOR_BOTTOM, 'K0')
        L.hline(hx0, hx1, DOOR_TOP, 'K1')
        for ry in (DOOR_FRAME_TOP + 8, 100, DOOR_BOTTOM - 8):
            L.set(fx0 + 2, ry, 'W5'); L.set(fx1 - 3, ry, 'W4')
    # Vetas de óxido / suciedad en el muro (tramado, superficies grandes)
    rnd = random.Random(7)
    for sx, sy, ln in [(66, 112, 18), (150, 98, 30), (232, 118, 14), (312, 104, 26), (362, 90, 34), (452, 110, 22),
                       (530, 100, 30), (648, 96, 36), (100, 60, 20), (600, 58, 16), (420, 58, 22)]:
        if any(fx0 - 1 <= sx <= fx1 for fx0, fx1, _, _ in DOORS):
            continue
        for y in range(sy, min(sy + ln, 136)):
            w = 2 if y < sy + ln * 0.6 else 1
            for x in range(sx, sx + w):
                if L.get(x, y) in ('W2', 'W3') and (x + y) % 2 == 0:
                    L.set(x, y, 'D1')
    return L


# ----------------------------------------------------------------------------------------------
# CAPA 2: suelo de baldosas
# ----------------------------------------------------------------------------------------------
def capa_suelo():
    L = Layer('02_suelo_baldosas')
    cx, cy = 400, 250
    for j in range(len(TILE_Y) - 1):
        for i in range(len(TILE_X) - 1):
            x0, x1, y0, y1 = TILE_X[i], TILE_X[i + 1], TILE_Y[j], TILE_Y[j + 1]
            mx, my = (x0 + x1) / 2, (y0 + y1) / 2
            d = ((mx - cx) / 300) ** 2 + ((my - cy) / 150) ** 2
            base, hi, lo = ('F2', 'F3', 'F1') if d < 0.9 else ('F1', 'F2', 'F0')
            L.rect(x0, y0, x1, y1, base)
            L.hline(x0 + 1, x1, y0 + 1, hi); L.vline(x0 + 1, y0 + 1, y1, hi)
            L.hline(x0 + 1, x1, y1 - 1, lo); L.vline(x1 - 1, y0 + 1, y1, lo)
            L.hline(x0, x1 + 1, y0, 'F0'); L.vline(x0, y0, y1 + 1, 'F0')
    L.hline(39, 670, TILE_Y[-1], 'F0'); L.vline(TILE_X[-1], 149, 374, 'F0')
    # Pernos en los cruces de juntas
    for y in TILE_Y[1:-1]:
        for x in TILE_X[1:-1]:
            L.set(x, y, 'F4'); L.set(x + 1, y, 'F1'); L.set(x, y + 1, 'F1'); L.set(x + 1, y + 1, 'F0')
    # Oclusión junto a los muros (tramado)
    L.rect(39, 149, 669, 151, 'F0')
    L.dither(39, 151, 669, 154, 'F1', 'F0')
    L.dither(39, 149, 43, 373, 'F1', 'F0'); L.dither(665, 149, 669, 373, 'F1', 'F0')
    L.dither(39, 369, 669, 373, 'F1', 'F0')
    # Manchas y grietas (suciedad por bloques)
    stains = [(236, 158, 22, 9), (585, 160, 26, 8), (130, 300, 30, 14), (300, 345, 40, 12), (560, 318, 28, 16),
              (360, 268, 18, 9), (205, 232, 14, 7), (640, 230, 16, 22), (480, 345, 24, 10), (100, 200, 14, 30)]
    rnd = random.Random(11)
    for sx, sy, sw, sh in stains:
        for y in range(sy, sy + sh):
            for x in range(sx, sx + sw):
                nx, ny = (x - sx - sw / 2) / (sw / 2), (y - sy - sh / 2) / (sh / 2)
                r = nx * nx + ny * ny + rnd.uniform(-0.18, 0.18)
                c = L.get(x, y)
                if c is None or c == 'F0':
                    continue
                if r < 0.45:
                    L.set(x, y, 'D1')
                elif r < 0.85 and (x + y) % 2 == 0:
                    L.set(x, y, 'D2' if c in ('F2', 'F3') else 'D1')
    cracks = [[(150, 190), (154, 194), (155, 199), (159, 203)], [(430, 300), (436, 303), (439, 309)],
              [(600, 270), (604, 266), (610, 265), (613, 260)], [(260, 352), (266, 356), (268, 362)],
              [(318, 200), (322, 205), (327, 207)]]
    for path in cracks:
        for (xa, ya), (xb, yb) in zip(path, path[1:]):
            L.line(xa, ya, xb, yb, 'F0')
        xa, ya = path[0]
        L.set(xa + 1, ya, 'F3')
    return L


# ----------------------------------------------------------------------------------------------
# CAPA 3: escritorio y mobiliario (literas, taquillas, escritorio en L, silla)
# ----------------------------------------------------------------------------------------------
def litera(L, y0, y1):
    x0, x1 = 41, 91
    L.rect(x0, y0, x1, y1, 'M0')
    L.rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, 'M2')
    # cabecero y piecero: dos tubos horizontales
    for ty in (y0 + 1, y0 + 5):
        L.hline(x0 + 1, x1 - 1, ty, 'M4'); L.hline(x0 + 1, x1 - 1, ty + 1, 'M3'); L.hline(x0 + 1, x1 - 1, ty + 2, 'M1')
    for ty in (y1 - 9, y1 - 5):
        L.hline(x0 + 1, x1 - 1, ty, 'M4'); L.hline(x0 + 1, x1 - 1, ty + 1, 'M3'); L.hline(x0 + 1, x1 - 1, ty + 2, 'M1')
    # largueros
    L.vline(x0 + 1, y0 + 1, y1 - 1, 'M4'); L.vline(x0 + 2, y0 + 1, y1 - 1, 'M3')
    L.vline(x1 - 3, y0 + 1, y1 - 1, 'M2'); L.vline(x1 - 2, y0 + 1, y1 - 1, 'M1')
    for px_, py_ in ((x0, y0), (x1 - 3, y0), (x0, y1 - 3), (x1 - 3, y1 - 3)):
        L.rect(px_, py_, px_ + 3, py_ + 3, 'M3'); L.set(px_ + 1, py_ + 1, 'M4'); L.box(px_, py_, px_ + 3, py_ + 3, 'M0')
    # colchón
    mx0, mx1, my0, my1 = x0 + 4, x1 - 4, y0 + 9, y1 - 10
    L.rect(mx0, my0, mx1, my1, 'B0')
    # almohada
    py0, py1 = my0 + 2, my0 + 17
    L.rect(mx0 + 3, py0, mx1 - 3, py1, 'P2')
    L.box(mx0 + 3, py0, mx1 - 3, py1, 'B0')
    L.hline(mx0 + 4, mx1 - 4, py0 + 1, 'P3'); L.vline(mx0 + 4, py0 + 1, py1 - 1, 'P3')
    L.hline(mx0 + 4, mx1 - 4, py1 - 2, 'P1'); L.vline(mx1 - 5, py0 + 2, py1 - 1, 'P1')
    L.line(mx0 + 12, py0 + 6, mx0 + 20, py0 + 8, 'P1'); L.line(mx0 + 22, py0 + 10, mx0 + 28, py0 + 9, 'P1')
    L.set(mx0 + 3, py0, None); L.set(mx1 - 4, py0, None); L.set(mx0 + 3, py1 - 1, None); L.set(mx1 - 4, py1 - 1, None)
    # sábana doblada y manta
    by0 = py1 + 2
    L.rect(mx0 + 1, by0, mx1 - 1, by0 + 3, 'P1'); L.hline(mx0 + 1, mx1 - 1, by0, 'P2')
    L.rect(mx0 + 1, by0 + 3, mx1 - 1, my1 - 1, 'B2')
    L.vline(mx1 - 2, by0 + 3, my1 - 1, 'B1'); L.hline(mx0 + 1, mx1 - 1, my1 - 2, 'B1')
    L.vline(mx0 + 1, by0 + 3, my1 - 1, 'B3')
    rnd = random.Random(y0)
    for k in range(3):                               # pliegues
        fy = by0 + 8 + k * (my1 - by0 - 10) // 3
        fx = mx0 + 4 + rnd.randint(0, 8)
        L.line(fx, fy, fx + 14 + rnd.randint(0, 8), fy + rnd.randint(-2, 3), 'B3')
        L.line(fx + 1, fy + 1, fx + 12, fy + 2, 'B1')
    for k in range(2):                               # manchas tramadas
        sx, sy = mx0 + 6 + rnd.randint(0, 18), by0 + 14 + rnd.randint(0, max(1, my1 - by0 - 26))
        for y in range(sy, sy + 7):
            for x in range(sx, sx + 11):
                if (x + y) % 2 == 0 and L.get(x, y) == 'B2':
                    L.set(x, y, 'B1')


def taquillas(L):
    x0, x1, y0, y1 = 108, 176, 66, 171
    L.rect(x0, y0, x1, y1, 'M2')
    L.box(x0, y0, x1, y1, 'M0')
    L.rect(x0 + 1, y0 + 1, x1 - 1, y0 + 4, 'M3'); L.hline(x0 + 1, x1 - 1, y0 + 1, 'M4'); L.hline(x0 + 1, x1 - 1, y0 + 4, 'M0')
    for dx0, dx1 in ((x0 + 1, 142), (143, x1 - 1)):
        L.box(dx0 + 1, y0 + 6, dx1 - 1, y1 - 6, 'M1')
        L.vline(dx0 + 2, y0 + 7, y1 - 7, 'M3'); L.hline(dx0 + 2, dx1 - 2, y0 + 7, 'M3')
        L.vline(dx1 - 3, y0 + 8, y1 - 7, 'M1')
        for ry in (y0 + 13, y0 + 16, y0 + 19, y1 - 20, y1 - 17, y1 - 14):   # rejillas
            L.hline(dx0 + 6, dx1 - 6, ry, 'M0'); L.hline(dx0 + 6, dx1 - 6, ry + 1, 'M3')
        hx = dx1 - 7
        L.rect(hx, 110, hx + 2, 122, 'M0'); L.vline(hx, 111, 121, 'M4')
        L.rect(dx0 + 10, y0 + 26, dx0 + 20, y0 + 30, 'M1'); L.hline(dx0 + 10, dx0 + 20, y0 + 26, 'M3')
    L.vline(142, y0 + 4, y1, 'M0')
    L.rect(x0 + 1, y1 - 5, x1 - 1, y1 - 1, 'M1'); L.hline(x0 + 1, x1 - 1, y1 - 5, 'M3')
    for k in range(5):                               # abolladuras / desgaste
        L.set(x0 + 9 + k * 13, y0 + 50 + (k * 7) % 20, 'M3')
        L.set(x0 + 10 + k * 13, y0 + 51 + (k * 7) % 20, 'M1')


def escritorio(L):
    # tablero: tramo horizontal y tramo vertical de la L
    L.rect(334, 133, 528, 187, 'M2'); L.rect(468, 133, 528, 263, 'M2')
    pts = [(334, 133), (527, 133), (527, 262), (468, 262), (468, 186), (334, 186)]
    for (xa, ya), (xb, yb) in zip(pts, pts[1:] + pts[:1]):
        L.line(xa, ya, xb, yb, 'M0')
    L.hline(335, 527, 134, 'M3'); L.vline(335, 134, 186, 'M3')
    L.hline(335, 468, 185, 'M4'); L.hline(469, 527, 261, 'M4')
    L.vline(526, 134, 262, 'M1'); L.vline(469, 186, 261, 'M3')
    L.hline(336, 526, 135, 'M1')                            # contacto con la pared
    for (sx, sy) in ((350, 150), (395, 180), (500, 240), (445, 150), (480, 205)):   # desgaste
        L.set(sx, sy, 'M3'); L.set(sx + 1, sy, 'M1')
    # frente del tramo horizontal: cajonera + hueco para las piernas
    L.rect(334, 187, 469, 217, 'M0')
    L.rect(335, 187, 342, 216, 'M1'); L.vline(335, 187, 216, 'M3')
    L.rect(342, 187, 379, 216, 'M1'); L.box(342, 187, 379, 216, 'M0')
    for dy0 in (189, 202):
        L.rect(344, dy0, 377, dy0 + 12, 'M2'); L.box(344, dy0, 377, dy0 + 12, 'M0')
        L.hline(345, 376, dy0 + 1, 'M3'); L.hline(345, 376, dy0 + 10, 'M1')
        L.rect(357, dy0 + 5, 364, dy0 + 7, 'M4'); L.hline(357, 364, dy0 + 7, 'M0')
    L.rect(379, 187, 468, 216, 'M0')                        # hueco oscuro bajo el tablero
    L.rect(379, 187, 468, 193, 'K1'); L.rect(383, 210, 468, 216, 'M1'); L.hline(383, 468, 210, 'M0')
    L.rect(379, 187, 383, 216, 'M1'); L.vline(379, 187, 216, 'M0'); L.vline(382, 187, 216, 'M0')
    L.rect(335, 216, 341, 219, 'M0'); L.rect(379, 216, 383, 219, 'M0')
    # frente del tramo vertical: armario bajo (sugiere el escondite)
    L.rect(468, 262, 528, 295, 'M1'); L.box(468, 262, 528, 295, 'M0')
    L.box(472, 265, 524, 291, 'M0'); L.rect(473, 266, 523, 290, 'M1')
    L.hline(473, 523, 266, 'M2'); L.vline(473, 266, 290, 'M2')
    L.dither(474, 280, 523, 290, 'M1', 'M0')
    for (fx) in (470, 521):
        L.rect(fx, 295, fx + 5, 298, 'M0')
    L.set(476, 269, 'M3'); L.set(520, 269, 'M3'); L.set(476, 287, 'M3'); L.set(520, 287, 'M3')


def silla(L):
    # silla de oficina vista desde atrás y arriba: base de 5 radios, columna, asiento, reposabrazos, respaldo
    for (ex, ey) in ((406, 242), (442, 242), (412, 250), (436, 250), (424, 237)):
        L.line(424, 243, ex, ey, 'W0'); L.line(424, 242, ex, ey - 1, 'W2')
        L.rect(ex - 1, ey, ex + 2, ey + 2, 'K0'); L.set(ex - 1, ey, 'W3')
    L.rect(422, 222, 427, 243, 'W0'); L.vline(423, 222, 242, 'W3'); L.vline(424, 222, 242, 'W2')
    L.ellipse(424, 243, 3, 2, 'W1'); L.set(423, 242, 'W3')
    # asiento (se ve por debajo y a los lados del respaldo)
    L.ellipse(424, 214, 17, 8, 'K0'); L.ellipse(424, 214, 16, 7, 'W2'); L.ellipse(424, 215, 15, 5, 'W1')
    L.hline(412, 437, 208, 'W3')
    # reposabrazos
    for ax in (405, 440):
        L.rect(ax, 198, ax + 4, 219, 'W1'); L.box(ax, 198, ax + 4, 219, 'K0')
        L.vline(ax + 1, 199, 218, 'W3'); L.rect(ax + 1, 216, ax + 3, 222, 'W0')
    # respaldo redondeado
    L.rect(410, 189, 439, 212, 'W2'); L.box(410, 189, 439, 212, 'K0')
    for (cx_, cy_) in ((410, 189), (438, 189), (410, 211), (438, 211)):
        L.set(cx_, cy_, None)
    L.hline(412, 437, 190, 'W4'); L.vline(411, 191, 210, 'W3'); L.hline(412, 437, 191, 'W3')
    L.vline(437, 191, 211, 'W1'); L.hline(411, 438, 210, 'W1')
    L.rect(414, 194, 435, 207, 'W1'); L.hline(414, 435, 194, 'W0'); L.vline(414, 194, 207, 'W0')
    L.hline(415, 434, 206, 'W2'); L.vline(434, 195, 207, 'W2')
    L.set(424, 200, 'W3'); L.set(425, 200, 'W0')


def capa_mobiliario():
    L = Layer('03_escritorio_mobiliario')
    litera(L, 135, 242)
    litera(L, 254, 369)
    taquillas(L)
    escritorio(L)
    silla(L)
    return L


# ----------------------------------------------------------------------------------------------
# CAPA 4: monitores CRT y dispositivos
# ----------------------------------------------------------------------------------------------
def crt(L, scr, top=6, side=4, bottom=7):
    x0, y0, x1, y1 = scr
    bx0, by0, bx1, by1 = x0 - side, y0 - top, x1 + side, y1 + bottom
    L.rect(bx0, by0, bx1, by1, 'C2')
    L.box(bx0, by0, bx1, by1, 'W0')
    L.rect(bx0 + 1, by0 + 1, bx1 - 1, by0 + top - 2, 'C3')             # tapa superior vista desde arriba
    L.hline(bx0 + 1, bx1 - 1, by0 + top - 2, 'C1')
    L.vline(bx1 - 2, by0 + top - 1, by1 - 1, 'C1'); L.hline(bx0 + 1, bx1 - 1, by1 - 2, 'C1')
    L.vline(bx0 + 1, by0 + top - 1, by1 - 2, 'C3')
    L.box(x0 - 1, y0 - 1, x1 + 1, y1 + 1, 'W0')
    for (k, c) in ((0, 'GRN'), (3, 'C1'), (5, 'C1')):
        L.set(bx1 - 4 - k, by1 - 4, c)
    L.hline(bx0 + 3, bx0 + 9, by1 - 4, 'C1')


def screen_static(L, scr, seed, dark=False):
    x0, y0, x1, y1 = scr
    rnd = random.Random(seed)
    tones = ['G1', 'G2', 'G2', 'G3', 'G3', 'G4'] if not dark else ['G0', 'G1', 'G1', 'G2', 'G2', 'G3']
    for y in range(y0, y1):
        for x in range(x0, x1):
            c = rnd.choice(tones)
            if y % 2 == 1 and c in ('G3', 'G4'):
                c = 'G2'
            L.set(x, y, c)


def round_corners(L, scr):
    x0, y0, x1, y1 = scr
    for (x, y) in ((x0, y0), (x1 - 1, y0), (x0, y1 - 1), (x1 - 1, y1 - 1)):
        L.set(x, y, 'W0')


def capa_crt():
    L = Layer('04_monitores_crt_dispositivos')
    # torre del PC (detrás, a la derecha)
    L.rect(511, 116, 526, 164, 'C1'); L.box(511, 116, 526, 164, 'W0')
    L.hline(512, 525, 117, 'C2'); L.vline(512, 117, 163, 'C2')
    for ry in (122, 128):
        L.rect(514, ry, 523, ry + 3, 'C2'); L.hline(514, 523, ry + 2, 'W0')
    for ry in range(138, 158, 3):
        L.hline(514, 523, ry, 'W0')
    L.set(522, 134, 'GRN')
    # monitores en orden de profundidad (los de arriba primero)
    crt(L, SCREENS['mon2']); crt(L, SCREENS['mon4'])
    crt(L, SCREENS['mon3'], top=7, bottom=8); crt(L, SCREENS['mon5'], top=5, bottom=6)
    crt(L, SCREENS['mon1'], top=8, side=5, bottom=8)
    # pantalla girada: cuerpo trasero, marco frontal y cristal
    L.poly([(479, 120), (507, 124), (509, 160), (494, 165), (494, 136)], 'C1')
    L.poly([(469, 121), (496, 129), (496, 163), (469, 156)], 'C2')
    for (xa, ya), (xb, yb) in zip([(469, 121), (496, 129), (496, 163), (469, 156)], [(496, 129), (496, 163), (469, 156), (469, 121)]):
        L.line(xa, ya, xb, yb, 'W0')
    L.line(479, 120, 507, 124, 'W0'); L.line(507, 124, 509, 160, 'W0'); L.line(509, 160, 496, 163, 'W0')
    L.line(480, 121, 505, 125, 'C3'); L.line(470, 122, 495, 130, 'C3')
    L.poly([(474, 127), (492, 134), (492, 157), (474, 150)], 'W0')
    L.poly(MON6, 'G0')
    for k, ly in enumerate((133, 137, 141, 145)):
        L.line(477, ly + (0 if k else 1), 486 - (k % 2) * 3, ly + 3, 'BLU')
    L.line(477, 148, 482, 150, 'G2')
    L.set(475, 129, 'G3')
    # contenidos de pantalla
    screen_static(L, SCREENS['mon1'], 3); screen_static(L, SCREENS['mon2'], 5, dark=True)
    x0, y0, x1, y1 = SCREENS['mon3']
    L.rect(x0, y0, x1, y1, 'G1'); L.dither(x0, y0 + 14, x1, y1, 'G1', 'G0')
    L.rect(418, 125, 427, 136, 'G4'); L.rect(424, 125, 427, 128, 'G2'); L.vline(424, 125, 129, 'G3'); L.hline(424, 427, 128, 'G3')
    L.vline(427, 128, 137, 'G3'); L.hline(418, 428, 136, 'G3')
    x0, y0, x1, y1 = SCREENS['mon4']
    L.rect(x0, y0, x1, y1, 'G0')
    pts = [(447, 114), (450, 112), (453, 113), (457, 108), (460, 109), (463, 104)]
    for a, b in zip(pts, pts[1:]):
        L.line(a[0], a[1], b[0], b[1], 'CYA')
    L.hline(x0 + 1, x1 - 1, y1 - 2, 'G1')
    x0, y0, x1, y1 = SCREENS['mon5']
    bars = ['G4', 'YEL', 'CYA', 'GRN', 'MAG', 'RED', 'BLU']
    bw = (x1 - x0) / len(bars)
    for k, c in enumerate(bars):
        L.rect(x0 + int(k * bw), y0, x0 + int((k + 1) * bw), y1 - 4, c)
    L.rect(x0, y1 - 4, x1, y1, 'G1'); L.rect(x0 + 2, y1 - 3, x0 + 8, y1 - 1, 'G3')
    for s in SCREENS.values():
        round_corners(L, s)
        L.set(s[0] + 1, s[1] + 1, 'G4')
    # teclado
    L.rect(398, 162, 445, 178, 'C2'); L.box(398, 162, 445, 178, 'M0'); L.hline(399, 444, 163, 'C3')
    for r in range(4):
        for k in range(10):
            L.rect(400 + k * 3, 165 + r * 3, 402 + k * 3, 167 + r * 3, 'C3'); L.set(401 + k * 3, 166 + r * 3, 'C1')
        for k in range(3):
            L.rect(433 + k * 3, 165 + r * 3, 435 + k * 3, 167 + r * 3, 'C3'); L.set(434 + k * 3, 166 + r * 3, 'C1')
    L.hline(405, 425, 176, 'C1')
    L.line(420, 161, 420, 152, 'M0')
    # ratón y cable
    L.rect(450, 166, 456, 174, 'C2'); L.box(450, 166, 456, 174, 'M0'); L.set(451, 167, 'C3'); L.vline(453, 167, 170, 'C1')
    L.line(453, 165, 455, 160, 'M0'); L.line(455, 160, 462, 156, 'M0')
    # lámpara de escritorio (bombilla con WRM; el resplandor lo pone la Light2D)
    L.ellipse(482, 177, 5, 2, 'M1'); L.hline(479, 486, 176, 'M3'); L.box(477, 175, 488, 180, 'M0')
    L.line(482, 176, 478, 165, 'M0'); L.line(483, 176, 479, 165, 'M3')
    L.line(478, 165, 471, 158, 'M0'); L.line(479, 165, 472, 158, 'M3')
    L.poly([(463, 150), (472, 153), (475, 158), (468, 165), (461, 160)], 'M2')
    for (xa, ya), (xb, yb) in zip([(463, 150), (472, 153), (475, 158), (468, 165), (461, 160)],
                                  [(472, 153), (475, 158), (468, 165), (461, 160), (463, 150)]):
        L.line(xa, ya, xb, yb, 'M0')
    L.line(464, 151, 471, 154, 'M4')
    L.line(463, 161, 467, 164, 'WRM'); L.set(464, 163, 'P3')
    # tramo derecho: teclado vertical, ratón, monitor de perfil
    L.rect(475, 189, 491, 221, 'C2'); L.box(475, 189, 491, 221, 'M0'); L.vline(476, 190, 220, 'C3')
    for r in range(9):
        for k in range(4):
            L.rect(478 + k * 3, 192 + r * 3, 480 + k * 3, 194 + r * 3, 'C3'); L.set(479 + k * 3, 193 + r * 3, 'C1')
    L.rect(478, 224, 488, 231, 'C2'); L.box(478, 224, 488, 231, 'M0'); L.set(479, 225, 'C3')
    L.line(488, 227, 499, 227, 'M0')
    L.rect(499, 205, 526, 222, 'C1'); L.box(499, 205, 526, 222, 'W0')         # pie / base
    L.hline(500, 525, 206, 'C2'); L.hline(503, 522, 210, 'W0'); L.hline(503, 522, 214, 'W0'); L.hline(503, 522, 218, 'W0')
    L.poly([(498, 166), (518, 164), (525, 172), (525, 204), (498, 204)], 'C2')        # frontal del CRT, girado 90 grados
    for (xa, ya), (xb, yb) in zip([(498, 166), (518, 164), (525, 172), (525, 204), (498, 204)],
                                  [(518, 164), (525, 172), (525, 204), (498, 204), (498, 166)]):
        L.line(xa, ya, xb, yb, 'W0')
    L.line(499, 167, 517, 165, 'C3'); L.vline(499, 168, 203, 'C3')
    L.poly([(503, 174), (512, 172), (521, 178), (521, 200), (503, 200)], 'C1')     # carcasa trasera en sombra
    L.line(503, 174, 512, 172, 'W0'); L.line(512, 172, 521, 178, 'W0'); L.vline(503, 174, 201, 'W0')
    L.hline(503, 521, 200, 'W0'); L.vline(521, 178, 201, 'W1')
    for ry in (182, 186, 190, 194):
        L.hline(507, 518, ry, 'W1')
    L.set(522, 218, 'GRN')
    return L


# ----------------------------------------------------------------------------------------------
# CAPA 5: carteles, cables y decoración
# ----------------------------------------------------------------------------------------------
FONT = {
    'W': ['X...X', 'X...X', 'X.X.X', 'X.X.X', '.X.X.'], 'A': ['.X.', 'X.X', 'XXX', 'X.X', 'X.X'],
    'R': ['XX.', 'X.X', 'XX.', 'X.X', 'X.X'], 'N': ['X..X', 'XX.X', 'X.XX', 'X..X', 'X..X'],
    'I': ['X', 'X', 'X', 'X', 'X'], 'G': ['.XX', 'X..', 'X.X', 'X.X', '.XX'],
}


def text(L, x, y, s, c):
    for ch in s:
        g = FONT[ch]
        L.pattern(x, y, g, {'X': c})
        x += len(g[0]) + 1


def cartel_warning(L, x0, y0, x1, y1, figura):
    L.rect(x0, y0, x1, y1, 'P2'); L.box(x0, y0, x1, y1, 'W0')
    L.vline(x1 - 2, y0 + 1, y1 - 1, 'P1'); L.hline(x0 + 1, x1 - 1, y1 - 2, 'P1')
    L.rect(x0 + 1, y0 + 1, x1 - 1, y0 + 9, 'RED')
    tw = 29
    text(L, x0 + (x1 - x0 - tw) // 2, y0 + 3, 'WARNING', 'P3')
    cx = (x0 + x1) // 2
    if figura == 'oso':
        L.pattern(cx - 6, y0 + 12, [
            '.XX......XX.', 'XXXX....XXXX', 'XXXXXXXXXXXX', '.XXXXXXXXXX.', '.XX.XXXX.XX.', '.X..XXXX..X.',
            '.XXXXXXXXXX.', '.XXXXXXXXXX.', '..XX.XX.XX..', '..XXXXXXXX..', '...XXXXXX...', '....XXXX....',
            '...XXXXXX...', '..XXXXXXXX..', '.XXXXXXXXXX.', 'XXXXXXXXXXXX'], {'X': 'K0'})
        L.set(cx - 4, y0 + 17, 'RED'); L.set(cx + 3, y0 + 17, 'RED')
    else:
        L.pattern(cx - 7, y0 + 11, [
            '..XX......XX...', '.XXXX....XXXX..', '.XXXXXXXXXXXX..', '..XXXXXXXXXX...', '..XX.XXXX.XX...',
            '..X...XX...X...', '..XXXXXXXXXX...', '...XX....XX....', '...X.X.X.X.X...', '....X.X.X.X....',
            '...XXXXXXXX....', '.XXXXXXXXXXXX..', 'XXXXXXXXXXXXXXX', 'XXXXXXXXXXXXXXX'], {'X': 'K0'})
        L.set(cx - 4, y0 + 15, 'RED'); L.set(cx + 3, y0 + 15, 'RED')
    for k, ly in enumerate(range(y1 - 8, y1 - 2, 2)):
        L.hline(x0 + 3, x1 - 4 - (k % 2) * 6, ly, 'W2')
    L.set(x1 - 5, y1 - 4, 'RED')


def senal_peligro(L, x0, y0, x1, y1):
    L.rect(x0, y0, x1, y1, 'P2'); L.box(x0, y0, x1, y1, 'W0')
    L.vline(x1 - 2, y0 + 1, y1 - 1, 'P1'); L.hline(x0 + 1, x1 - 1, y1 - 2, 'P1')
    cx = (x0 + x1) // 2
    tri = ['......X......', '.....XYX.....', '.....XYX.....', '....XYYYX....', '....XYKYX....', '...XYYKYYX...',
           '...XYYKYYX...', '..XYYYKYYYX..', '..XYYYYYYYX..', '.XYYYYKYYYYX.', '.XYYYYYYYYYX.', 'XXXXXXXXXXXXX']
    L.pattern(cx - 6, y0 + 3, tri, {'X': 'K0', 'Y': 'YEL', 'K': 'K0'})
    L.hline(x0 + 3, x1 - 4, y1 - 9, 'W2'); L.hline(x0 + 3, x1 - 6, y1 - 6, 'W2'); L.hline(x0 + 5, x1 - 5, y1 - 4, 'W2')


def cartel_radiacion(L, x0, y0, x1, y1):
    L.rect(x0, y0, x1, y1, 'P2'); L.box(x0, y0, x1, y1, 'W0')
    L.vline(x1 - 2, y0 + 1, y1 - 1, 'P1'); L.hline(x0 + 1, x1 - 1, y1 - 2, 'P1')
    L.rect(x0 + 1, y0 + 1, x1 - 1, y0 + 9, 'RED')
    for hx in range(x0 + 3, x1 - 3, 4):                   # franja de aviso (sin texto: no cabe a 25 px)
        L.rect(hx, y0 + 4, hx + 2, y0 + 6, 'P3')
    cx, cy = (x0 + x1) // 2, y0 + 19
    L.pattern(cx - 6, cy - 6, [
        '..XXX...XXX..', '.XXXX...XXXX.', '.XXXXX.XXXXX.', 'XXXXX...XXXXX', 'XXXX.....XXXX', '......X......',
        '.....XXX.....', '......X......', '.....XXX.....', '....XXXXX....', '...XXXXXXX...', '....XXXXX....'], {'X': 'K0'})
    for k, ly in enumerate(range(y1 - 7, y1 - 2, 2)):
        L.hline(x0 + 3, x1 - 4 - (k % 2) * 5, ly, 'W2')
    L.set(x1 - 4, y1 - 4, 'RED'); L.set(x1 - 5, y1 - 4, 'RED')


def cable(L, path, mask_layers):
    for (xa, ya), (xb, yb) in zip(path, path[1:]):
        tmp = Layer('tmp')
        tmp.line(xa, ya, xb, yb, 'M0')
        for y in range(H):
            for x in range(min(xa, xb) - 1, max(xa, xb) + 2):
                if tmp.get(x, y) and all(m.get(x, y) is None for m in mask_layers):
                    L.set(x, y, 'K1')
                    if L.get(x - 1, y) is None and all(m.get(x - 1, y) is None for m in mask_layers) and (y % 3 == 0):
                        L.set(x - 1, y, 'W3')


def capa_decoracion(mask_layers):
    L = Layer('05_carteles_cables_decoracion')
    cartel_warning(L, 52, 66, 84, 111, 'oso')
    senal_peligro(L, 185, 77, 202, 103)
    cartel_radiacion(L, 325, 69, 352, 104)
    cartel_warning(L, 480, 58, 512, 102, 'oso2')
    senal_peligro(L, 537, 77, 555, 103)
    # caja de interruptores con LED (LED de pared: Light2D en 294,93)
    L.rect(288, 90, 301, 113, 'M2'); L.box(288, 90, 301, 113, 'M0')
    L.hline(289, 300, 91, 'M3'); L.vline(289, 91, 112, 'M3')
    L.rect(291, 97, 298, 109, 'M1'); L.box(291, 97, 298, 109, 'M0')
    L.rect(293, 100, 296, 105, 'M3'); L.hline(293, 296, 104, 'M0')
    L.set(293, 93, 'LED'); L.set(294, 93, 'LED'); L.set(293, 94, 'GRN'); L.set(294, 94, 'GRN')
    L.set(298, 93, 'RED')
    # cables del techo: dos a la caja y un mazo hacia los monitores (por detrás de ellos)
    cable(L, [(292, 38), (292, 60), (291, 75), (292, 90)], mask_layers)
    cable(L, [(296, 38), (297, 56), (297, 78), (296, 90)], mask_layers)
    for (xa, xb, yb) in ((371, 376, 118), (377, 382, 112), (386, 394, 84), (393, 402, 84), (401, 408, 90), (406, 412, 86)):
        mid = (xa + xb) // 2 + 2
        cable(L, [(xa, 38), (xa + 1, 55), (mid, 72), (xb, yb)], mask_layers)
    for y in range(38, 41):
        for x in range(368, 410):
            if L.get(x, y) == 'K1':
                L.set(x, y + 0, 'K1')
    L.rect(367, 37, 412, 40, 'M0'); L.hline(368, 411, 37, 'M3')            # canaleta del techo
    L.rect(289, 37, 300, 40, 'M0'); L.hline(290, 299, 37, 'M3')
    # papeles del tramo izquierdo (bajo el teléfono), taza y nota
    L.poly([(346, 158), (362, 156), (365, 172), (349, 175)], 'P2')
    for (xa, ya), (xb, yb) in zip([(346, 158), (362, 156), (365, 172), (349, 175)], [(362, 156), (365, 172), (349, 175), (346, 158)]):
        L.line(xa, ya, xb, yb, 'P1')
    L.rect(352, 160, 368, 176, 'P3'); L.box(352, 160, 368, 176, 'P1')
    L.vline(367, 161, 176, 'P1'); L.hline(353, 367, 175, 'P1')
    for ly in (163, 166, 169, 172):
        L.hline(354, 364 - (ly % 2) * 3, ly, 'P1')
    L.rect(373, 163, 383, 175, 'P2'); L.box(373, 163, 383, 175, 'W0')
    L.rect(374, 164, 382, 167, 'R1'); L.hline(374, 382, 164, 'P1'); L.set(375, 165, 'R2')
    L.vline(374, 167, 174, 'P3'); L.vline(381, 167, 174, 'P1')
    L.rect(383, 166, 386, 172, 'W0'); L.rect(383, 167, 385, 171, 'P2'); L.set(383, 168, 'W0'); L.set(383, 169, 'W0')
    L.rect(388, 156, 397, 162, 'YEL'); L.box(388, 156, 397, 162, 'W0'); L.hline(390, 395, 158, 'R1')
    # papeles del tramo derecho
    L.rect(474, 236, 496, 251, 'P3'); L.box(474, 236, 496, 251, 'P1'); L.hline(475, 495, 250, 'P1')
    for ly in (239, 242, 245):
        L.hline(477, 492 - (ly % 2) * 4, ly, 'P1')
    L.set(495, 236, 'P1'); L.set(494, 237, 'P1')
    for k in range(6):                                  # pila de papeles
        L.hline(500, 524, 246 + k, 'P2' if k % 2 else 'P1')
    L.rect(500, 224, 525, 246, 'P3'); L.box(500, 224, 525, 246, 'P1')
    L.box(499, 223, 526, 253, 'W0')
    for ly in (228, 231, 234, 237, 240):
        L.hline(503, 521 - (ly % 3) * 3, ly, 'P1')
    L.rect(505, 227, 508, 238, 'W1'); L.rect(514, 228, 516, 236, 'W1')
    return L


# ----------------------------------------------------------------------------------------------
# CAPA 6: sombras y detalles ambientales (máscara: baja un tono la rampa del material)
# ----------------------------------------------------------------------------------------------
def capa_sombras():
    S = Layer('06_sombras_ambiente')
    S.rect(91, 140, 95, 245, 1); S.rect(91, 257, 95, 369, 1)               # literas
    S.dither(41, 242, 93, 245, 1, None)
    S.poly([(176, 149), (190, 149), (193, 171), (176, 171)], 1)            # taquillas
    S.dither(176, 171, 192, 174, 1, None)
    S.rect(336, 217, 469, 222, 1); S.dither(336, 222, 469, 224, 1, None)   # escritorio
    S.rect(528, 140, 532, 296, 1); S.dither(532, 140, 534, 296, 1, None)
    S.rect(470, 298, 532, 301, 1)
    S.ellipse(426, 244, 20, 8, 1)                                         # silla
    S.rect(408, 215, 442, 218, 1)
    for fx0, fx1, hx0, hx1 in DOORS:                                       # interior del marco
        S.vline(hx1, DOOR_TOP, DOOR_BOTTOM, 1)
    return S


# ----------------------------------------------------------------------------------------------
# Composición y exportación
# ----------------------------------------------------------------------------------------------
def compose(layers, shadow):
    out = [[None] * W for _ in range(H)]
    for L in layers:
        for y in range(H):
            row, src = out[y], L.px[y]
            for x in range(W):
                if src[x] is not None:
                    row[x] = src[x]
    shadow_result = Layer('06_sombras_ambiente_resultado')
    for y in range(H):
        for x in range(W):
            if shadow.px[y][x]:
                k = out[y][x]
                # la sombra cae sobre suelo, pared y muebles bajos, no sobre pantallas ni acentos
                if k in RAMP_DOWN:
                    out[y][x] = RAMP_DOWN[k]
                    shadow_result.set(x, y, out[y][x])
    return out, shadow_result


def png_bytes(rows, rgba):
    h, w = len(rows), len(rows[0])
    raw = bytearray()
    for r in rows:
        raw.append(0)
        for c in r:
            raw += bytes(c) if rgba else bytes(c[:3])
    def chunk(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6 if rgba else 2, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(bytes(raw), 9)) + chunk(b'IEND', b''))


def layer_rgba(L):
    return [[(ALL[k] + (255,)) if k else (0, 0, 0, 0) for k in row] for row in L.px]


def main():
    est = capa_estructura()
    sue = capa_suelo()
    # el suelo solo se ve donde la estructura deja hueco: se recorta al área del piso
    for y in range(H):
        for x in range(W):
            if not (149 <= y < 374 and 39 <= x < 670):
                sue.px[y][x] = None
    mob = capa_mobiliario()
    crt_ = capa_crt()
    deco = capa_decoracion([mob, crt_])
    sh = capa_sombras()
    layers = [est, sue, mob, crt_, deco]
    final, sh_res = compose(layers, sh)

    os.makedirs(os.path.join(HERE, 'capas'), exist_ok=True)
    stack = []
    for L in layers + [sh_res]:
        p = os.path.join(HERE, 'capas', L.name + '.png')
        open(p, 'wb').write(png_bytes(layer_rgba(L), True))
        stack.append(L)
    mask = [[(0, 0, 0, 255) if v else (0, 0, 0, 0) for v in row] for row in sh.px]
    open(os.path.join(HERE, 'capas', '06b_sombras_mascara.png'), 'wb').write(png_bytes(mask, True))

    rgb = [[ALL[k] for k in row] for row in final]
    exp = os.path.join(ROOT, '04_export', 'sp_fondo_oficina_px_v01.png')
    open(exp, 'wb').write(png_bytes(rgb, False))

    # OpenRaster (Krita / GIMP / MyPaint): mismas capas, orden de abajo a arriba
    ora = os.path.join(HERE, 'oficina_px_v01.ora')
    with zipfile.ZipFile(ora, 'w') as z:
        z.writestr(zipfile.ZipInfo('mimetype'), 'image/openraster')
        xml = ['<?xml version="1.0" encoding="UTF-8"?>', f'<image version="0.0.5" w="{W}" h="{H}">', '<stack>']
        for L in reversed(stack):
            xml.append(f'<layer name="{L.name}" src="data/{L.name}.png" x="0" y="0" opacity="1.0" visibility="visible"/>')
        xml += ['</stack>', '</image>']
        z.writestr('stack.xml', '\n'.join(xml))
        for L in stack:
            z.writestr(f'data/{L.name}.png', png_bytes(layer_rgba(L), True))
        z.writestr('mergedimage.png', png_bytes(rgb, False))
        z.writestr('Thumbnails/thumbnail.png', png_bytes([r[::3] for r in rgb[::3]], False))

    # Paleta (GIMP .gpl)
    with open(os.path.join(HERE, 'paleta_oficina_v01.gpl'), 'w', encoding='utf-8') as f:
        f.write('GIMP Palette\nName: Oficina px v01\nColumns: 8\n#\n')
        for k, c in list(PAL.items()) + list(ACCENT.items()):
            f.write(f'{c[0]:3d} {c[1]:3d} {c[2]:3d}\t{k}{" (acento)" if k in ACCENT else ""}\n')
    print('ok', exp)


if __name__ == '__main__':
    main()
