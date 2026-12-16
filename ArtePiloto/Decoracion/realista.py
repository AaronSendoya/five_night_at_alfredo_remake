"""
Versión 'realista con toque pixel art' de luminarias y elementos de Mantenimiento, dibujada a la resolución
nativa del fondo (1 px del sprite = 1 px del fondo, k = 1), con el criterio de las lámparas pintadas de la Cocina:
contorno negro de 2 px, carcasa metálica con bisel claro arriba y sombra abajo, tornillos, difusor/lente con
reflejo, y sombra proyectada nítida (alfa plano) sobre la pared.
Uso (desde la raíz del proyecto): python ArtePiloto/Decoracion/realista.py
"""
import os, sys, random
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from _base import C, save, text, text_w

K = (8, 8, 10)
SHADOW = (8, 10, 12, 110)          # sombra proyectada: color plano, sin degradado


def thick_outline(c, col=K, width=2):
    for _ in range(width):
        add = []
        for y in range(c.h):
            for x in range(c.w):
                if c.px[y][x] is None and any(c.get(x + dx, y + dy) not in (None,) and c.get(x + dx, y + dy)[3] == 255
                                                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    add.append((x, y))
        for x, y in add: c.set(x, y, col)


def drop_shadow(c, dx=3, dy=4):
    src = [r[:] for r in c.px]
    for y in range(c.h):
        for x in range(c.w):
            if src[y][x] is None and 0 <= x - dx < c.w and 0 <= y - dy < c.h and src[y - dy][x - dx] is not None and src[y - dy][x - dx][3] == 255:
                c.px[y][x] = SHADOW


def screw(c, x, y):
    c.rect(x - 1, y - 1, x + 2, y + 2, (70, 74, 80)); c.set(x - 1, y - 1, (150, 156, 160)); c.set(x + 1, y + 1, (30, 32, 36)); c.set(x, y, (40, 42, 46))


def metal_box(c, x0, y0, x1, y1, base, hi, lo, bevel=2):
    c.rect(x0, y0, x1, y1, base)
    c.rect(x0, y0, x1, y0 + bevel, hi); c.rect(x0, y0, x0 + 1, y1, hi)
    c.rect(x0, y1 - bevel, x1, y1, lo); c.rect(x1 - 1, y0, x1, y1, lo)


def grain(c, x0, y0, x1, y1, seed, amp=6, cell=2):
    """Textura de material: variación de tono por bloques de 2x2 (sin ruido de píxel suelto)."""
    r = random.Random(seed)
    for by in range(y0, y1, cell):
        for bx in range(x0, x1, cell):
            d = r.randint(-amp, amp)
            for y in range(by, min(by + cell, y1)):
                for x in range(bx, min(bx + cell, x1)):
                    p = c.get(x, y)
                    if p and p[3] == 255: c.set(x, y, tuple(max(0, min(255, v + d)) for v in p[:3]))


# ---------------------------------------------------------------- DESPENSA: luminaria colgante (como la Cocina)
def luminaria_tubo():
    W, H = 420, 640                    # filas 0-611: luminaria (el tubo del fondo cae en 588-610); 612-639: su sombra en el suelo
    c = C(W, H)
    base, hi, lo = (50, 56, 64), (92, 100, 108), (30, 34, 40)
    hx0, hx1, hy0, hy1 = 6, W - 6, 566, 594
    # varillas de suspensión (como la Cocina: gruesas, con brillo lateral) y florón en el techo
    for rx in (60, W - 68):
        c.rect(rx - 8, 0, rx + 16, 7, (58, 62, 68)); c.rect(rx - 8, 0, rx + 16, 2, (100, 106, 112)); c.rect(rx - 8, 6, rx + 16, 7, (28, 30, 34))
        c.rect(rx, 7, rx + 8, hy0 - 6, (44, 48, 54)); c.rect(rx + 1, 7, rx + 3, hy0 - 6, (92, 98, 106)); c.rect(rx + 7, 7, rx + 8, hy0 - 6, (26, 28, 32))
        c.rect(rx - 3, hy0 - 8, rx + 11, hy0, (62, 66, 72)); c.rect(rx - 3, hy0 - 8, rx + 11, hy0 - 6, (110, 116, 122))   # abrazadera
    metal_box(c, hx0 + 8, hy0, hx1 - 8, hy1, base, hi, lo, 3)
    for (x0, x1, flip) in ((hx0, hx0 + 10, False), (hx1 - 10, hx1, True)):
        for y in range(hy0 + 2, hy1 + 4):
            for x in range(x0, x1):
                c.set(x, y, (66, 72, 80) if (x - x0 < 3 and not flip) or (x1 - x < 3 and flip) else (44, 48, 56))
    for sx in (40, 140, W - 140, W - 40): screw(c, sx, hy0 + 8)
    c.rect(hx0 + 16, hy0 + 13, hx1 - 16, hy0 + 15, (40, 44, 52))
    c.set(W - 40, hy0 + 18, (150, 40, 34)); c.set(W - 39, hy0 + 18, (150, 40, 34))
    grain(c, hx0 + 10, hy0 + 3, hx1 - 10, hy1 - 3, 3, 4)
    c.rect(hx0 + 10, hy1, hx1 - 10, hy1 + 14, (34, 38, 44))                              # marco del difusor
    c.rect(hx0 + 14, hy1 + 2, hx1 - 14, hy1 + 12, (214, 222, 214)); c.rect(hx0 + 14, hy1 + 2, hx1 - 14, hy1 + 4, (240, 248, 242))
    c.rect(hx0 + 14, hy1 + 10, hx1 - 14, hy1 + 12, (170, 180, 172))
    for x in range(hx0 + 60, hx1 - 40, 70): c.rect(x, hy1 + 5, x + 18, hy1 + 7, (250, 255, 250))
    thick_outline(c)
    # sombra de la luminaria colgante sobre el suelo (proyectada hacia abajo, plana)
    for y in range(618, 634):
        for x in range(hx0 + 14 + (634 - y) // 3, hx1 - 14 - (634 - y) // 3):
            if c.px[y][x] is None: c.px[y][x] = (6, 8, 10, 70)
    save('luminaria_tubo', [c])


# ---------------------------------------------------------------- OFICINA: piloto rojo industrial sobre la puerta
def indicador_rojo():
    W, H = 44, 34
    c = C(W, H)
    metal_box(c, 2, H - 9, W - 2, H - 1, (70, 74, 80), (118, 124, 130), (40, 42, 46), 2)  # placa de anclaje
    screw(c, 6, H - 5); screw(c, W - 7, H - 5)
    c.rect(9, H - 13, W - 9, H - 9, (54, 56, 60)); c.rect(9, H - 13, W - 9, H - 12, (96, 100, 106))   # cuello
    # cúpula roja con reflejo
    cx, cy, rx, ry = W / 2 - 0.5, H - 13, 12, 12
    for y in range(0, H - 12):
        for x in range(W):
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d <= 1:
                col = (232, 64, 48) if d < 0.35 else (196, 40, 32) if d < 0.7 else (132, 22, 20)
                if x > cx + 3 and d > 0.4: col = (110, 18, 18)
                c.set(x, y, col)
    c.rect(int(cx) - 6, cy - 9, int(cx) - 2, cy - 7, (255, 196, 176)); c.set(int(cx) - 7, cy - 6, (255, 150, 130))
    c.set(int(cx) - 5, cy - 6, (250, 120, 100))
    # jaula protectora
    for x in (int(cx) - 6, int(cx), int(cx) + 6):
        for y in range(1, H - 12):
            if c.get(x, y): c.set(x, y, (44, 44, 48))
    for y in (cy - 6,):
        for x in range(W):
            if c.get(x, y) and c.get(x, y)[0] > 100: c.set(x, y, (44, 44, 48))
    thick_outline(c, K, 1)
    drop_shadow(c, 2, 3)
    save('indicador_rojo', [c])


# ---------------------------------------------------------------- MANTENIMIENTO
def foco_enjaulado():
    W, H = 40, 50
    c = C(W, H)
    metal_box(c, 12, 0, 28, 6, (70, 72, 76), (116, 120, 124), (40, 42, 46))               # soporte de pared
    screw(c, 15, 3); screw(c, 25, 3)
    c.rect(18, 6, 22, 12, (48, 50, 54)); c.rect(18, 6, 19, 12, (96, 100, 104))
    metal_box(c, 8, 12, 32, 18, (64, 66, 70), (110, 114, 118), (36, 38, 42))               # portalámparas
    for y in range(18, 46):                                                                # bombilla
        for x in range(6, 34):
            d = ((x - 19.5) / 12) ** 2 + ((y - 31) / 14) ** 2
            if d <= 1: c.set(x, y, (252, 236, 186) if d < 0.3 else (236, 200, 120) if d < 0.75 else (196, 150, 80))
    c.rect(13, 22, 16, 30, (255, 252, 236))
    for x in (6, 13, 20, 27, 33):                                                          # jaula
        for y in range(18, 47):
            if ((x - 19.5) / 14) ** 2 + ((y - 31) / 15.5) ** 2 <= 1: c.set(x, y, (58, 56, 50))
    for y in (24, 33, 42):
        for x in range(4, 36):
            if ((x - 19.5) / 14.5) ** 2 + ((y - 31) / 15.5) ** 2 <= 1: c.set(x, y, (58, 56, 50))
    thick_outline(c, K, 1); drop_shadow(c, 2, 3)
    save('foco_enjaulado', [c])


def papel(c, x0, y0, x1, y1, base, seed):
    c.rect(x0, y0, x1, y1, base)
    grain(c, x0, y0, x1, y1, seed, 5, 3)
    r = random.Random(seed)
    for _ in range((x1 - x0) * (y1 - y0) // 900):                                          # manchas de humedad
        sx, sy = r.randrange(x0, x1 - 8), r.randrange(y0, y1 - 6)
        for y in range(sy, sy + r.randint(4, 8)):
            for x in range(sx, sx + r.randint(6, 12)):
                p = c.get(x, y)
                if p: c.set(x, y, tuple(max(0, v - 14) for v in p[:3]))


def plano():
    W, H = 160, 118
    c = C(W, H)
    blue, line = (34, 64, 112), (176, 198, 224)
    papel(c, 0, 0, W - 4, H - 4, blue, 21)
    for x in range(8, W - 4, 12): c.rect(x, 2, x + 1, H - 6, (44, 76, 126))
    for y in range(8, H - 4, 12): c.rect(2, y, W - 6, y + 1, (44, 76, 126))
    c.rect(3, 3, W - 7, 5, line); c.rect(3, H - 9, W - 7, H - 7, line); c.rect(3, 3, 5, H - 7, line); c.rect(W - 9, 3, W - 7, H - 7, line)
    # endoesqueleto (vista frontal) con articulaciones
    L = line; ox = 22
    c.rect(ox + 8, 12, ox + 24, 26, L); c.rect(ox + 10, 14, ox + 22, 24, blue)
    c.rect(ox + 12, 17, ox + 15, 20, L); c.rect(ox + 18, 17, ox + 21, 20, L); c.rect(ox + 13, 22, ox + 20, 23, L)
    c.rect(ox + 15, 26, ox + 17, 32, L)
    c.rect(ox + 4, 32, ox + 28, 34, L); c.rect(ox + 6, 34, ox + 26, 56, L); c.rect(ox + 8, 36, ox + 24, 54, blue)
    for y in range(38, 54, 4): c.rect(ox + 10, y, ox + 22, y + 1, L)
    for (ax, ay) in ((ox + 2, 34), (ox + 29, 34)):
        c.rect(ax, ay, ax + 2, ay + 18, L); c.rect(ax - 1, ay + 17, ax + 3, ay + 20, L); c.rect(ax, ay + 20, ax + 2, ay + 34, L)
    for lx in (ox + 9, ox + 21):
        c.rect(lx, 56, lx + 2, 74, L); c.rect(lx - 1, 73, lx + 3, 76, L); c.rect(lx, 76, lx + 2, 94, L); c.rect(lx - 3, 94, lx + 5, 97, L)
    # cotas y notas técnicas
    c.rect(ox - 6, 12, ox - 5, 97, L); c.rect(ox - 9, 12, ox - 2, 13, L); c.rect(ox - 9, 96, ox - 2, 97, L)
    for k, y in enumerate(range(18, 74, 9)):
        c.rect(70, y, 70 + (64 if k % 2 == 0 else 48), y + 2, L)
        c.rect(66, y, 68, y + 2, (220, 90, 70) if k == 2 else L)
    metal_box(c, 66, 82, W - 12, H - 12, (40, 72, 120), (60, 94, 140), (30, 54, 94), 1)  # cajetín
    for k in range(2): text(c, 70 + 0, 86 + k * 8, 'ENDO-01' if k == 0 else 'REV 7', line)
    c.rect(W - 40, 86, W - 16, 92, (230, 70, 60)); text(c, W - 38, 87, 'NO', (240, 230, 220))
    # cinta adhesiva y esquina doblada
    for (tx, ty) in ((-2, -2), (W - 22, -2)):
        c.rect(tx + 2, ty + 2, tx + 22, ty + 10, (204, 190, 140)); c.rect(tx + 2, ty + 2, tx + 22, ty + 3, (226, 214, 170))
    for i in range(12):
        for j in range(12 - i): c.set(W - 5 - j, H - 5 - i, None)
    for i in range(12): c.rect(W - 16 + i, H - 5 - i, W - 15 + i, H - 4 - i, (24, 48, 88))
    thick_outline(c, K, 1); drop_shadow(c, 3, 4)
    save('plano', [c])


def panel_herramientas():
    W, H = 178, 124
    c = C(W, H)
    metal_box(c, 0, 0, W - 4, H - 4, (92, 96, 100), (138, 142, 146), (54, 56, 60), 3)     # marco metálico
    board = (128, 94, 58)
    c.rect(6, 6, W - 10, H - 10, board); grain(c, 6, 6, W - 10, H - 10, 5, 5, 3)
    for y in range(11, H - 12, 8):                                                       # agujeros del tablero perforado
        for x in range(11, W - 12, 8):
            c.set(x, y, (60, 42, 24)); c.set(x + 1, y, (60, 42, 24)); c.set(x, y + 1, (78, 56, 34)); c.set(x + 1, y + 1, (150, 116, 76))
    for (sx, sy) in ((4, 4), (W - 9, 4), (4, H - 9), (W - 9, H - 9)): screw(c, sx + 1, sy + 1)
    M, Mh, Ml = (150, 154, 160), (210, 214, 218), (90, 94, 100)
    def hook(x, y): c.rect(x, y, x + 2, y + 4, (60, 60, 64))
    # llave inglesa
    hook(18, 14); c.rect(16, 18, 24, 26, M); c.rect(18, 20, 22, 24, board); c.rect(18, 26, 22, 60, M); c.rect(18, 26, 19, 60, Mh); c.rect(21, 26, 22, 60, Ml)
    c.rect(15, 58, 25, 66, M); c.rect(17, 60, 23, 64, board)
    # martillo
    hook(40, 14); c.rect(32, 18, 52, 28, M); c.rect(32, 18, 52, 20, Mh); c.rect(32, 26, 52, 28, Ml); c.rect(40, 28, 45, 66, (150, 52, 40)); c.rect(40, 28, 41, 66, (196, 84, 62))
    # destornilladores
    for k, col in enumerate(((196, 162, 50), (60, 110, 170))):
        x = 60 + k * 10; hook(x + 1, 14)
        c.rect(x + 1, 18, x + 3, 38, Mh); c.rect(x, 38, x + 4, 60, col); c.rect(x, 38, x + 1, 60, tuple(min(255, v + 40) for v in col))
    # alicates
    hook(88, 14); c.rect(84, 18, 88, 30, M); c.rect(92, 18, 96, 30, M); c.rect(86, 28, 94, 34, Ml)
    c.rect(83, 34, 87, 62, (164, 48, 38)); c.rect(93, 34, 97, 62, (164, 48, 38)); c.rect(83, 34, 84, 62, (204, 80, 60))
    # rollo de cable y caja etiquetada
    for r in range(10, 3, -2):
        for a in range(0, 360, 4):
            import math
            c.set(int(118 + r * math.cos(math.radians(a))), int(36 + r * math.sin(math.radians(a))), (40, 40, 44) if r % 4 else (180, 60, 40))
    metal_box(c, 134, 16, W - 14, 56, (62, 66, 72), (100, 104, 110), (38, 40, 46), 2)
    c.rect(138, 22, W - 18, 32, (206, 200, 180)); text(c, 140, 25, 'CABLE', (40, 36, 32))
    for y in (38, 46): c.rect(138, y, W - 18, y + 2, (44, 46, 52))
    # bandejas de piezas clasificadas
    for k in range(5):
        x = 12 + k * 32
        metal_box(c, x, 76, x + 28, 106, (70, 74, 82), (110, 114, 122), (42, 44, 50), 2)
        c.rect(x + 4, 80, x + 24, 86, (204, 198, 176)); c.rect(x + 6, 82, x + 6 + 4 + k * 2, 84, (60, 56, 50))
        for j in range(4):
            c.rect(x + 5 + j * 5, 92 + (j % 2) * 4, x + 8 + j * 5, 95 + (j % 2) * 4, ((196, 150, 60), M, (184, 82, 40), Mh, M)[k])
    text(c, 12, H - 18, 'NO TOCAR', (36, 26, 16))
    thick_outline(c, K, 1); drop_shadow(c, 3, 4)
    save('panel_herramientas', [c])


if __name__ == '__main__':
    for f in (luminaria_tubo, indicador_rojo, foco_enjaulado):   # plano y panel retirados de Mantenimiento
        f()
    print('sprites realistas generados')
