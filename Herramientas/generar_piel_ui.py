"""Genera la piel industrial de la interfaz (pixel art, sin suavizado). Salida: /home/claude/ui/out/Industrial/*.png"""
import os, random
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Game', 'UI', 'Industrial')
os.makedirs(OUT, exist_ok=True)
rng = random.Random(7)

# Paleta (la misma para todo: acero gastado, ámbar de señalización, LED rojo/verde, texto hueso)
T = (0, 0, 0, 0)
OUTL = (14, 13, 12, 255)
ST_K = (30, 31, 33, 255)
ST_D = (48, 50, 52, 255)
ST_M = (72, 75, 77, 255)
ST_L = (102, 105, 106, 255)
ST_H = (142, 143, 138, 255)
REC = (20, 21, 22, 255)
REC2 = (27, 28, 30, 255)
RIV = (128, 129, 125, 255)
RIV_D = (36, 36, 35, 255)
AMB = (226, 164, 60, 255)
AMB_D = (140, 94, 30, 255)
AMB_K = (70, 46, 16, 255)
RED = (204, 54, 44, 255)
RED_D = (112, 28, 22, 255)
RED_K = (60, 16, 14, 255)
GRN = (112, 204, 92, 255)
GRN_D = (40, 82, 36, 255)
BONE = (232, 226, 208, 255)
BONE_D = (150, 144, 128, 255)
RUST = (104, 70, 44, 255)


def save(a, name):
    Image.fromarray(np.array(a, dtype=np.uint8), 'RGBA').save(f'{OUT}/{name}.png')


def blank(w, h):
    return [[T for _ in range(w)] for _ in range(h)]


def octagon(w, h, c):
    def inside(x, y):
        if not (0 <= x < w and 0 <= y < h): return False
        return x + y >= c and (w - 1 - x) + y >= c and x + (h - 1 - y) >= c and (w - 1 - x) + (h - 1 - y) >= c
    return inside


def wear(a, mask, amount, light, dark):
    """Desgaste: rayones y picaduras sueltas sobre el metal (siempre los mismos: semilla fija)."""
    h, w = len(a), len(a[0])
    for _ in range(int(w * h * amount)):
        x, y = rng.randrange(w), rng.randrange(h)
        if mask(x, y): a[y][x] = light if rng.random() < 0.5 else dark


def housing(n, cut, inset, name, rivets=True, led=False):
    """Carcasa de botón físico: bisel de acero, remaches y un hueco oscuro donde va la tapa."""
    a = blank(n, n)
    ins = octagon(n, n, cut)
    rec = lambda x, y: octagon(n - 2 * inset, n - 2 * inset, max(1, cut - inset + 1))(x - inset, y - inset)
    for y in range(n):
        for x in range(n):
            if not ins(x, y): continue
            edge = not (ins(x - 1, y) and ins(x + 1, y) and ins(x, y - 1) and ins(x, y + 1))
            if edge: a[y][x] = OUTL; continue
            # bisel: arriba/izquierda claro, abajo/derecha oscuro
            d_tl = min(x, y); d_br = min(n - 1 - x, n - 1 - y)
            if not ins(x - 2, y - 2): a[y][x] = ST_H
            elif not ins(x + 2, y + 2): a[y][x] = ST_K
            else: a[y][x] = ST_M if (x + y) % 7 else ST_L
            if rec(x, y):
                redge = not (rec(x - 1, y) and rec(x + 1, y) and rec(x, y - 1) and rec(x, y + 1))
                if redge:
                    # labio del hueco: sombra arriba, brillo abajo (está hundido)
                    a[y][x] = ST_K if (y < n / 2 or x < n / 2) and not (y > n / 2 and x > n / 2) else ST_L
                else:
                    a[y][x] = REC
    wear(a, lambda x, y: ins(x, y) and not rec(x, y) and a[y][x] in (ST_M, ST_L), 0.04, ST_L, ST_D)
    if rivets:
        for (rx, ry) in [(cut // 2 + 1, cut // 2 + 1), (n - 2 - cut // 2, cut // 2 + 1), (cut // 2 + 1, n - 2 - cut // 2), (n - 2 - cut // 2, n - 2 - cut // 2)]:
            if ins(rx, ry) and not rec(rx, ry):
                a[ry][rx] = RIV
                if ins(rx + 1, ry + 1) and not rec(rx + 1, ry + 1): a[ry + 1][rx + 1] = RIV_D
    save(a, name)


def cap(n, cut, name, pressed=False):
    """Tapa del botón, en grises claros: el juego la tiñe (reposo, activo, sin uso) multiplicando el color."""
    a = blank(n, n)
    ins = octagon(n, n, cut)
    hi, mid, lo, rim = ((150, 150, 150, 255), (186, 186, 186, 255), (226, 226, 226, 255), (96, 96, 96, 255)) if pressed else \
        ((236, 236, 236, 255), (204, 204, 204, 255), (150, 150, 150, 255), (90, 90, 90, 255))
    for y in range(n):
        for x in range(n):
            if not ins(x, y): continue
            edge = not (ins(x - 1, y) and ins(x + 1, y) and ins(x, y - 1) and ins(x, y + 1))
            if edge: a[y][x] = rim; continue
            if not ins(x - 2, y - 2): a[y][x] = hi
            elif not ins(x + 2, y + 2): a[y][x] = lo
            else: a[y][x] = mid
    # textura antideslizante: puntos en rejilla muy sutiles
    for y in range(4, n - 4, 3):
        for x in range(4 + (y // 3) % 2, n - 4, 3):
            if ins(x - 2, y - 2) and ins(x + 2, y + 2): a[y][x] = (194, 194, 194, 255) if not pressed else (176, 176, 176, 255)
    save(a, name)


def led(name, core, dark, glow=True):
    a = blank(6, 6)
    for y in range(6):
        for x in range(6):
            if (x in (0, 5) and y in (0, 5)): continue
            a[y][x] = OUTL if (x in (0, 5) or y in (0, 5)) else dark
    if glow:
        for (x, y) in [(2, 2), (3, 2), (2, 3), (3, 3)]: a[y][x] = core
        a[2][2] = (255, 246, 220, 255)
    save(a, name)


def ring(n, thick, name):
    """Anillo de progreso (relleno radial). Blanco: el color lo pone la imagen."""
    a = blank(n, n)
    c = (n - 1) / 2
    for y in range(n):
        for x in range(n):
            d = ((x - c) ** 2 + (y - c) ** 2) ** 0.5
            if c - thick <= d <= c: a[y][x] = (255, 255, 255, 255)
    save(a, name)


def joystick_base(n, name):
    a = blank(n, n)
    ins = octagon(n, n, 14)
    c = (n - 1) / 2
    R = n * 0.37
    for y in range(n):
        for x in range(n):
            if not ins(x, y): continue
            edge = not (ins(x - 1, y) and ins(x + 1, y) and ins(x, y - 1) and ins(x, y + 1))
            d = ((x - c) ** 2 + (y - c) ** 2) ** 0.5
            if edge: a[y][x] = OUTL
            elif not ins(x - 2, y - 2): a[y][x] = ST_H
            elif not ins(x + 2, y + 2): a[y][x] = ST_K
            else: a[y][x] = ST_M if (x * 3 + y) % 11 else ST_L
            if d <= R + 1.0 and not edge:
                if d > R: a[y][x] = ST_K if (y < c) else ST_L          # labio del pozo
                else: a[y][x] = REC2 if d > R - 3 else REC
    # marcas de las 8 direcciones en el pozo
    import math
    for k in range(8):
        ang = k * math.pi / 4
        for r in (R - 2.2, R - 1.2):
            x, y = int(round(c + r * math.cos(ang))), int(round(c + r * math.sin(ang)))
            a[y][x] = AMB_D if k % 2 == 0 else ST_D
    wear(a, lambda x, y: ins(x, y) and a[y][x] in (ST_M, ST_L), 0.035, ST_L, ST_D)
    for (rx, ry) in [(7, 7), (n - 8, 7), (7, n - 8), (n - 8, n - 8)]:
        a[ry][rx] = RIV; a[ry + 1][rx + 1] = RIV_D
    save(a, name)


def joystick_knob(n, name):
    """Perilla de goma negra con un punto ámbar (la referencia del pulgar)."""
    a = blank(n, n)
    c = (n - 1) / 2
    R = n / 2 - 0.5
    for y in range(n):
        for x in range(n):
            d = ((x - c) ** 2 + (y - c) ** 2) ** 0.5
            if d > R: continue
            if d > R - 1.2: a[y][x] = OUTL; continue
            # luz arriba-izquierda
            l = ((x - c * 0.7) ** 2 + (y - c * 0.6) ** 2) ** 0.5
            a[y][x] = (64, 64, 66, 255) if l < R * 0.45 else (44, 44, 46, 255) if l < R * 0.8 else (28, 28, 30, 255)
    for (x, y) in [(int(c) - 4, int(c) - 5), (int(c) - 3, int(c) - 5), (int(c) - 4, int(c) - 4)]: a[y][x] = (96, 96, 98, 255)
    for dy in range(-1, 2):
        for dx in range(-1, 2):
            if abs(dx) + abs(dy) <= 1: a[int(c) + dy][int(c) + dx] = AMB
    a[int(c) - 1][int(c)] = (255, 220, 150, 255)
    save(a, name)


def plate(name, body, rim_top, rim_bot, accent=None, inverted=False, alpha=255):
    """Placa de botón para menús (9-slice 16x16, borde 5): chapa atornillada."""
    n = 16
    a = blank(n, n)
    for y in range(n):
        for x in range(n):
            corner = (x in (0, n - 1) and y in (0, n - 1))
            if corner: continue
            if x in (0, n - 1) or y in (0, n - 1): a[y][x] = OUTL; continue
            top, bot = (rim_bot, rim_top) if inverted else (rim_top, rim_bot)
            if y == 1 or x == 1: a[y][x] = top
            elif y >= n - 3 or x == n - 2: a[y][x] = bot
            else: a[y][x] = body
            if accent and (y == 2 or y == n - 4) and 3 <= x <= n - 4: a[y][x] = accent
    for (x, y) in [(3, 3), (n - 4, 3), (3, n - 5), (n - 4, n - 5)]:
        a[y][x] = RIV if not inverted else ST_L
    if alpha < 255:
        for y in range(n):
            for x in range(n):
                if a[y][x][3] and a[y][x] != OUTL: a[y][x] = a[y][x][:3] + (alpha,)
    save(a, name)


def frame(name):
    """Marco de consola (9-slice 32x32, borde 12): acero grueso con remaches y una pantalla oscura adentro."""
    n = 32
    a = blank(n, n)
    for y in range(n):
        for x in range(n):
            if x in (0, n - 1) or y in (0, n - 1): a[y][x] = OUTL; continue
            inner = 9 <= x <= n - 10 and 9 <= y <= n - 10
            if inner:
                a[y][x] = (12, 13, 14, 236)
                continue
            lip = x in (8, n - 9) or y in (8, n - 9)
            if lip:
                a[y][x] = ST_K if (y == 8 or x == 8) else ST_L
                continue
            if y <= 1 or x <= 1: a[y][x] = ST_H
            elif y >= n - 3 or x >= n - 3: a[y][x] = ST_K
            else: a[y][x] = ST_D if (x + 2 * y) % 9 else ST_M
    wear(a, lambda x, y: a[y][x] in (ST_D, ST_M), 0.05, ST_M, ST_K)
    for (x, y) in [(4, 4), (n - 5, 4), (4, n - 5), (n - 5, n - 5)]:
        a[y][x] = RIV; a[y + 1][x + 1] = RIV_D; a[y][x + 1] = ST_L
    save(a, name)


def hazard(name):
    """Franja de peligro (tile 16x8)."""
    a = blank(16, 8)
    for y in range(8):
        for x in range(16):
            a[y][x] = AMB if ((x + y) // 4) % 2 == 0 else (24, 22, 20, 255)
    for x in range(16):
        a[0][x] = OUTL; a[7][x] = OUTL
    save(a, name)


def scanlines(name):
    a = blank(1, 2)
    a[0][0] = (0, 0, 0, 0); a[1][0] = (0, 0, 0, 46)
    save(a, name)


def slider_parts():
    # canal hundido (9-slice 12x8, borde 3)
    a = blank(12, 8)
    for y in range(8):
        for x in range(12):
            if x in (0, 11) or y in (0, 7): a[y][x] = OUTL
            elif y == 1: a[y][x] = RIV_D
            elif y == 6: a[y][x] = ST_L
            else: a[y][x] = REC
    save(a, 'slider_canal')
    a = blank(8, 6)
    for y in range(6):
        for x in range(8):
            a[y][x] = AMB if 1 <= y <= 4 else AMB_D
            if y == 1: a[y][x] = (250, 206, 120, 255)
    save(a, 'slider_relleno')
    # tirador: palanca de acero 10x16
    a = blank(10, 16)
    for y in range(16):
        for x in range(10):
            if x in (0, 9) or y in (0, 15): a[y][x] = OUTL if not (x in (0, 9) and y in (0, 15)) else T; continue
            a[y][x] = ST_H if (x == 1 or y == 1) else ST_K if (x == 8 or y == 14) else ST_L
    for y in (5, 7, 9):
        for x in range(3, 7): a[y][x] = ST_K
    save(a, 'slider_tirador')


# --------------------------------------------------------------------------------------------------------------
# Íconos 16x16 dibujados a mano (W hueso, A ámbar, R rojo, K oscuro). Se les agrega una sombra de 1 px.
ICONS = {
'icon_mano': [
"................",
".......WW.......",
"....WW.WW.WW....",
"....WW.WW.WW....",
"....WW.WW.WW.WW.",
"....WW.WW.WW.WW.",
"....WW.WW.WW.WW.",
"....WWWWWWWWWWW.",
".WW.WWWWWWWWWWW.",
".WWWWWWWWWWWWWW.",
"..WWWWWWWWWWWWW.",
"..WWWWWWWWWWWW..",
"...WWWWWWWWWWW..",
"....WWWWWWWWW...",
".....WWWWWWW....",
"................"],
'icon_esconderse': [
"................",
"..WWWWWWWWWWWW..",
"..W..........W..",
"..W.WWWWWWWW.W..",
"..W.W......W.W..",
"..W.WWWWWWWW.W..",
"..W..........W..",
"..W.WWWWWWWW.W..",
"..W.W..AA..W.W..",
"..W.W.AAAA.W.W..",
"..W.W..AA..W.W..",
"..W.WWWWWWWW.W..",
"..W..........W..",
"..WWWWWWWWWWWW..",
"..WW........WW..",
"................"],
'icon_salir': [
"................",
".WWWWWWW........",
".W.....W........",
".W.....W....A...",
".W.....W....AA..",
".W.....W.AAAAAA.",
".W..W..W.AAAAAAA",
".W.....W.AAAAAA.",
".W.....W....AA..",
".W.....W....A...",
".W.....W........",
".W.....W........",
".WWWWWWW........",
"................",
"................",
"................"],
'icon_telefono': [
"................",
"..WWWWWWWWWWWW..",
".WWWWWWWWWWWWWW.",
".WWW........WWW.",
".WW..........WW.",
"......WWWW......",
".....WWWWWW.....",
"....WWWWWWWW....",
"...WWWW..WWWW...",
"...WWW.AA.WWW...",
"...WWW.AA.WWW...",
"...WWWW..WWWW...",
"...WWWWWWWWWW...",
"...WWWWWWWWWW...",
"................",
"................"],
'icon_camaras': [
"................",
"................",
".WWWWWWWWWW.....",
".W.R......WW.WW.",
".W.........WWWW.",
".W.........WWWW.",
".W.......WW.WW..",
".WWWWWWWWWW.....",
".....WW.........",
".....WW.........",
"..WWWWWWWW......",
"..WWWWWWWW......",
"................",
"................",
"................",
"................"],
'icon_fusible': [
"................",
"......WWWW......",
".....WWWWWW.....",
".....W....W.....",
".....WAAAAW.....",
".....W.AA.W.....",
".....W..A.W.....",
".....W.A..W.....",
".....WAAA.W.....",
".....W..A.W.....",
".....W.AA.W.....",
".....WAAAAW.....",
".....W....W.....",
".....WWWWWW.....",
"......WWWW......",
"................"],
'icon_interruptor': [
"................",
"....WWWWWWWW....",
"....W......W....",
"....W.....AW....",
"....W....AAW....",
"....W...AA.W....",
"....W..AA..W....",
"....W.WWW..W....",
"....W.WWW..W....",
"....W......W....",
"....W.R..G.W....",
"....W......W....",
"....WWWWWWWW....",
"................",
"................",
"................"],
'icon_ventilacion': [
"................",
".WWWWWWWWWWWWWW.",
".W............W.",
".W.WWWWWWWWWW.W.",
".W............W.",
".W.WWWWWWWWWW.W.",
".W............W.",
".W.WWWWWWWWWW.W.",
".W............W.",
".W.WWWWWWWWWW.W.",
".W............W.",
".W.WWWWWWWWWW.W.",
".W............W.",
".WWWWWWWWWWWWWW.",
"................",
"................"],
'icon_linterna_encender': [
"................",
"................",
"................",
"..............A.",
"..........WW.A..",
".........WWA....",
".WWKKWWWWWWA....",
".WWWWWWWWWWA.AAA",
".WWWWWWWWWWA.AAA",
".WWWWWWWWWWA....",
".........WWA....",
"..........WW.A..",
"..............A.",
"................",
"................",
"................"],
'icon_linterna_apagar': [
"................",
"..............R.",
".............R..",
"............R...",
"..........WR....",
".........WRW....",
".WWKKWWWWRWW....",
".WWWWWWWRWWW....",
".WWWWWWRWWWW....",
".WWWWWRWWWWW....",
".....R...WWW....",
"....R.....WW....",
"...R............",
"..R.............",
".R..............",
"................"],
'icon_correr': [
"................",
"..........WW....",
"..........WW....",
".......WWWW.....",
"......WWWWWWW...",
".....W.WWW..W...",
".AA....WWW......",
".......WWWW.....",
"..AAA.WW..WW....",
"......W....WW...",
".....WW.....W...",
"....WW......W...",
"..AA........WW..",
"................",
"................",
"................"],
'icon_manivela': [
"................",
".....WWWWWW.....",
"...WW......WW...",
"..W....AA....W..",
"..W...AA.....W..",
".W...AAAAA....W.",
".W.....AA.....W.",
".W....AA......W.",
".W...AA.......W.",
"..W..........W..",
"..W..........W..",
"...WW......WW...",
".....WW..WW.....",
".......WW.......",
".......WW.......",
"......WWWW......"],
'icon_pausa': [
"................",
"................",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"...WWWW..WWWW...",
"................",
"................",
"................"],
}
CMAP = {'W': BONE, 'A': AMB, 'R': RED, 'G': GRN, 'K': OUTL, '.': T}


def icon(name, rows):
    h, w = len(rows), len(rows[0])
    a = blank(w + 1, h + 1)
    # sombra (1 px abajo a la derecha) para leerse sobre metal claro u oscuro
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != '.': a[y + 1][x + 1] = (10, 9, 8, 220)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != '.': a[y][x] = CMAP[ch]
    save(a, name)


if __name__ == '__main__':
    housing(48, 10, 6, 'carcasa_grande')
    housing(32, 7, 4, 'carcasa_media')
    housing(30, 7, 4, 'carcasa_chica')
    housing(24, 5, 3, 'carcasa_mini', rivets=False)
    cap(36, 7, 'tapa_grande'); cap(36, 7, 'tapa_grande_presionada', True)
    cap(24, 5, 'tapa_media'); cap(24, 5, 'tapa_media_presionada', True)
    cap(22, 5, 'tapa_chica'); cap(22, 5, 'tapa_chica_presionada', True)
    cap(18, 4, 'tapa_mini'); cap(18, 4, 'tapa_mini_presionada', True)
    led('led_apagado', RED_K, (34, 20, 18, 255), glow=False)
    led('led_ambar', AMB, AMB_K); led('led_verde', GRN, GRN_D); led('led_rojo', RED, RED_K)
    ring(56, 4, 'anillo_progreso')
    joystick_base(64, 'joystick_base')
    joystick_knob(30, 'joystick_perilla')
    plate('placa_normal', ST_M, ST_L, ST_K)
    plate('placa_resaltada', ST_L, ST_H, ST_D, accent=AMB_D)
    plate('placa_presionada', ST_D, ST_L, ST_K, inverted=True)
    plate('placa_desactivada', (42, 43, 44, 255), (54, 55, 56, 255), (30, 31, 32, 255), alpha=200)
    plate('placa_alerta', RED_D, RED, RED_K)
    plate('placa_alerta_resaltada', (140, 36, 28, 255), (236, 96, 80, 255), RED_K, accent=AMB)
    plate('placa_alerta_presionada', RED_K, RED, (40, 10, 9, 255), inverted=True)
    plate('etiqueta', (18, 19, 20, 255), ST_D, OUTL, alpha=225)
    frame('marco_consola')
    hazard('franja_peligro')
    scanlines('lineas_crt')
    slider_parts()
    for k, v in ICONS.items():
        assert all(len(r) == 16 for r in v) and len(v) == 16, k
        icon(k, v)
    print('ok', len(os.listdir(OUT)))


# ---------- Fase 2: monitor de cámaras y ventilación (piezas huecas, para no tapar la imagen) ----------
W = (255, 255, 255, 255)
SH = (0, 0, 0, 170)


def hollow_frame(name):
    """Marco hueco 16x16 (borde 4): línea clara de 1 px con sombra interior, esquinas reforzadas en L
    y centro transparente. Es blanco para teñirlo desde Unity (ColorTint del botón)."""
    n = 16
    a = blank(n, n)
    for y in range(n):
        for x in range(n):
            e = min(x, y, n - 1 - x, n - 1 - y)
            if e == 1: a[y][x] = W
            elif e == 2: a[y][x] = SH
            # refuerzo de esquina: la línea exterior (fila/columna 0) solo en los 4 px de cada esquina
            elif e == 0 and (min(x, n - 1 - x) < 4 and min(y, n - 1 - y) < 4): a[y][x] = W
    for (cx, cy) in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)):
        a[cy][cx] = T
    save(a, name)


def selection_frame(name):
    """Marco de sala activa 16x16 (borde 5): línea doble de 2 px y un velo muy suave adentro."""
    n = 16
    a = blank(n, n)
    for y in range(n):
        for x in range(n):
            e = min(x, y, n - 1 - x, n - 1 - y)
            if e in (0, 1): a[y][x] = W
            elif e == 2: a[y][x] = SH
            elif e == 3: a[y][x] = T
            else: a[y][x] = (255, 255, 255, 46)
    for (cx, cy) in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)):
        a[cy][cx] = T
    save(a, name)


def viewfinder_corner(name):
    """Esquina de visor de cámara 12x12 (arriba-izquierda; las otras se reflejan en Unity)."""
    n = 12
    a = blank(n, n)
    for i in range(n):
        for t in (0, 1):
            a[t][i] = W; a[i][t] = W
        if i >= 2:
            a[2][i] = SH; a[i][2] = SH
    a[2][2] = SH
    save(a, name)


hollow_frame('marco_hueco')
selection_frame('marco_seleccion')
viewfinder_corner('esquina_visor')
