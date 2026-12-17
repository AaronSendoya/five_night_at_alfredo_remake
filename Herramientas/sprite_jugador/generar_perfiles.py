"""Redibuja los cuadros de perfil del guardia (32x52) y limpia los de frente.

Perfil: conserva la cabeza original (filas 0-22 del cuadro de caminar a la derecha) y dibuja de nuevo torso,
brazo cercano, piernas y zapatos con un ciclo de paso coherente. La izquierda es el espejo exacto de la derecha.
Frente: la mitad derecha del torso se toma en espejo de la mitad izquierda del cuadro en fase opuesta, lo que
borra los restos oscuros de la linterna antigua y deja las dos manos iguales.

Uso:  python generar_perfiles.py <carpeta_originales> <carpeta_salida> [manos_salida.txt]
"""
import os
import sys

import numpy as np
from PIL import Image

W, H = 32, 52
A = (8, 10, 10)          # contorno
OUT_SOFT = (28, 34, 34)  # contorno interior / pelo oscuro
SKIN, SKIN_S, SKIN_D = (249, 213, 186), (228, 164, 124), (204, 134, 101)
BLUE, BLUE_D, BLUE_L = (60, 73, 173), (50, 45, 106), (70, 106, 201)
SLEEVE, SLEEVE_D = (42, 48, 52), (34, 40, 42)
PANT, PANT_D = (42, 48, 52), (34, 40, 42)
PANT_FAR, PANT_FAR_D = (29, 33, 36), (23, 28, 29)
SHOE = [(90, 97, 97), (129, 139, 139), (214, 225, 211), (255, 255, 255), (149, 157, 147)]
SHOE_FAR = [(60, 66, 66), (90, 97, 97), (149, 157, 147), (170, 178, 168), (110, 118, 112)]


class Canvas:
    def __init__(self):
        self.c = np.zeros((H, W, 4), np.uint8)

    def put(self, x, y, col):
        if 0 <= x < W and 0 <= y < H:
            self.c[y, x, :3] = col
            self.c[y, x, 3] = 255

    def blit(self, src, dx=0, dy=0):
        for y in range(src.shape[0]):
            for x in range(src.shape[1]):
                if src[y, x, 3] > 127:
                    self.put(x + dx, y + dy, tuple(int(v) for v in src[y, x, :3]))

    def region(self, mask, fill, outline=A):
        """Pinta una máscara con relleno (función x,y -> color) y contorno de 1 px alrededor."""
        ys, xs = np.nonzero(mask)
        ring = np.zeros_like(mask)
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            ring |= np.roll(np.roll(mask, dy, 0), dx, 1)
        ring &= ~mask
        for y, x in zip(*np.nonzero(ring)):
            self.put(x, y, outline)
        for y, x in zip(ys, xs):
            self.put(x, y, fill(x, y))


def capsule(x0, y0, x1, y1, r):
    """Máscara de un trazo grueso entre dos puntos (centro de píxel)."""
    yy, xx = np.mgrid[0:H, 0:W]
    px, py = xx + 0.5, yy + 0.5
    vx, vy = x1 - x0, y1 - y0
    L2 = vx * vx + vy * vy or 1e-6
    t = np.clip(((px - x0) * vx + (py - y0) * vy) / L2, 0, 1)
    d = np.hypot(px - (x0 + t * vx), py - (y0 + t * vy))
    return d <= r


def shoe(cv, x, y, far=False, lift=0):
    """Zapato de perfil mirando a la derecha; (x, y) = esquina superior izquierda, 8x6."""
    p = SHOE_FAR if far else SHOE
    rows = ["AWXXXXA.",
            "AYZZZXXA",
            "AYZZZZXA",
            "AYZaaZZA",
            "AWYYYYYA",
            ".AAAAAA."]
    m = {"A": A, "W": p[0], "X": p[1], "Z": p[2], "a": p[3], "Y": p[4]}
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != ".":
                cv.put(x + i, y + j - lift, m[ch])


def leg(cv, hip_x, hip_y, foot_x, lift, far):
    """Pierna desde la cadera al tobillo (fila 45) y su zapato debajo (filas 45-50)."""
    ank_y = 45 - lift
    col, dcol = (PANT_FAR, PANT_FAR_D) if far else (PANT, PANT_D)
    m = capsule(hip_x, hip_y, foot_x + 3.0, ank_y, 1.9)
    m[ank_y + 1:, :] = False
    cv.region(m, lambda x, y: dcol if x <= hip_x - 1 + (y - hip_y) * (foot_x + 3 - hip_x) / max(1, ank_y - hip_y) - 0.5 else col)
    shoe(cv, foot_x, 45, far, lift)


def torso(cv, dy):
    """Torso de perfil (hacia la derecha): camiseta azul, espalda en sombra, cinturón y cadera."""
    top, bot = 23 + dy, 40 + dy
    m = np.zeros((H, W), bool)
    for y in range(top, bot + 1):
        x0, x1 = 12, 19
        if y == top: x0, x1 = 13, 18
        m[y, x0:x1 + 1] = True

    def fill(x, y):
        if y >= bot - 1: return PANT_D if x <= 13 else PANT          # cadera / pantalón
        if y == bot - 2: return OUT_SOFT                              # cinturón
        if x == 12: return BLUE_D
        if x == 19 and top + 3 <= y <= bot - 5: return BLUE_L         # pecho iluminado
        if y >= bot - 4: return BLUE_D if x <= 14 else BLUE           # bajo de la camiseta
        return BLUE
    cv.region(m, fill)


def arm(cv, dy, elbow, hand, far=False):
    """Brazo: manga negra corta, antebrazo de piel y puño de 3x3. Devuelve el centro del puño."""
    sx, sy = 16.0, 25.0 + dy
    ex, ey = elbow[0], elbow[1] + dy
    hx, hy = hand[0], hand[1] + dy
    skin, skin_s = (SKIN_S, SKIN_D) if far else (SKIN, SKIN_S)
    upper = capsule(sx, sy, ex, ey, 1.25)
    fore = capsule(ex, ey, hx, hy, 1.35)
    fist = capsule(hx, hy, hx + 0.01, hy, 1.7)
    allm = upper | fore | fist
    sleeve_end = sy + 2.5
    cv.region(allm, lambda x, y: (SLEEVE_D if far else SLEEVE) if y + 0.5 < sleeve_end and upper[y, x] and not fist[y, x]
              else (skin_s if (x + 0.5 < hx - 0.6 and fist[y, x]) or (y + 0.5 > hy + 0.9) else skin))
    # pliegue de la manga
    for x in range(W):
        y = int(sleeve_end)
        if 0 <= y < H and upper[y, x] and allm[y, x]:
            cv.put(x, y, SLEEVE_D)
    return hx, hy


def side_frame(head, dy, near_foot, far_foot, near_lift, far_lift, elbow, hand, head_dx=0):
    cv = Canvas()
    hip_x, hip_y = 15.5, 40.5 + dy
    # orden: pierna lejana, torso, pierna cercana, cabeza, brazo cercano
    leg(cv, hip_x - 0.5, hip_y, far_foot, far_lift, True)
    torso(cv, dy)
    leg(cv, hip_x + 0.5, hip_y, near_foot, near_lift, False)
    cv.blit(head, head_dx, dy)
    hx, hy = arm(cv, dy, elbow, hand)
    a = cv.c
    # el puño: punto de agarre de la linterna (misma convención que la tabla antigua: 2 px por delante, fila de abajo)
    rows = np.nonzero(a[:, :, 3] > 0)
    return a, (int(round(hx)) + 3, int(round(hy)) + 2)


def build_side(orig):
    src = np.asarray(Image.open(os.path.join(orig, "sp_player_caminar_derecha_sinlinterna",
                                             "sp_player_caminar_derecha_sinlinterna_0.png")).convert("RGBA")).copy()
    head = src[:23].copy()
    out = {}
    # pie: x de la esquina izquierda del zapato (el zapato mide 8). Cuerpo centrado en 15,5 -> pie neutro en 12.
    N = 12
    walk = [  # dy, pie cercano, pie lejano, alzado cercano, alzado lejano, codo, puño
        (1, N + 3, N - 3, 0, 0, (15.0, 31.0), (19.0, 34.5)),
        (0, N + 1, N - 2, 0, 1, (15.5, 31.0), (19.5, 34.0)),
        (1, N - 3, N + 3, 0, 0, (16.0, 31.0), (20.0, 33.5)),
        (0, N - 2, N + 1, 1, 0, (15.5, 31.0), (19.5, 34.0)),
    ]
    run = [
        (1, N + 5, N - 5, 0, 1, (14.5, 30.5), (18.5, 33.5)),
        (0, N + 2, N - 3, 0, 4, (15.5, 30.5), (20.0, 32.5)),
        (1, N - 5, N + 5, 1, 0, (16.5, 30.5), (21.0, 31.5)),
        (0, N - 3, N + 2, 4, 0, (15.5, 30.5), (20.0, 32.5)),
    ]
    idle = [
        (0, N + 1, N - 1, 0, 0, (15.5, 31.5), (19.0, 35.0)),
        (1, N + 1, N - 1, 0, 0, (15.5, 31.5), (19.0, 35.0)),
    ]
    for name, seq, hdx in (("caminar", walk, 0), ("correr", run, 1), ("reposo", idle, 0)):
        for i, (dy, nf, ff, nl, fl, el, ha) in enumerate(seq):
            out[(name, i)] = side_frame(head, dy, nf, ff, nl, fl, el, ha, hdx)
    return out


def mirror_front(orig, folder, n, phase_shift):
    """Frente: mitad derecha del torso (filas 22-41) = espejo de la mitad izquierda del cuadro en fase opuesta."""
    frames = [np.asarray(Image.open(os.path.join(orig, folder, f"{folder}_{i}.png")).convert("RGBA")).copy() for i in range(n)]
    res = []
    for i, f in enumerate(frames):
        g = frames[(i + phase_shift) % n]
        o = f.copy()
        for y in range(22, 42):
            for x in range(16, 32):
                o[y, x] = g[y, 31 - x]
        res.append(o)
    return res


def lowest_skin(a, x0, x1):
    best = None
    for y in range(H):
        for x in range(x0, x1):
            r, g, b, al = a[y, x]
            r, g, b, al = int(r), int(g), int(b), int(al)
            if al > 0 and r > 190 and g > 120 and b > 90 and r > b + 40:
                best = (x, y) if best is None or y >= best[1] else best
    return best


def main():
    orig, out = sys.argv[1], sys.argv[2]
    hands_out = sys.argv[3] if len(sys.argv) > 3 else None
    os.makedirs(out, exist_ok=True)
    table = {}

    def save(folder, i, a):
        d = os.path.join(out, folder)
        os.makedirs(d, exist_ok=True)
        Image.fromarray(a, "RGBA").save(os.path.join(d, f"{folder}_{i}.png"))

    lamp_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Art", "Props",
                             "sp_linterna_mano", "sp_linterna_mano_48.png")   # 48 de 64 = apuntando a la derecha
    side = build_side(orig)
    for (name, i), (a, fist) in side.items():
        right = f"sp_player_{name}_derecha" + ("" if name == "reposo" else "_sinlinterna")
        left = f"sp_player_{name}_izquierda" + ("" if name == "reposo" else "_sinlinterna")
        save(right, i, a)
        save(left, i, a[:, ::-1].copy())
        table[f"{right}_{i}"] = fist
        table[f"{left}_{i}"] = (W - fist[0], fist[1])
        if name != "reposo":
            # versión con la linterna dibujada (la usan la vista de ventilación y el minijuego)
            lamp = np.asarray(Image.open(lamp_path).convert("RGBA"))
            cv = Canvas(); cv.c = a.copy()
            cv.blit(lamp, fist[0] - lamp.shape[1] // 2, fist[1] - lamp.shape[0] // 2)
            save(f"sp_player_{name}_derecha", i, cv.c)
            save(f"sp_player_{name}_izquierda", i, cv.c[:, ::-1].copy())

    for folder, n, shift in (("sp_player_caminar_frente_sinlinterna", 4, 2), ("sp_player_correr_frente_sinlinterna", 4, 2),
                             ("sp_player_reposo_frente", 2, 0), ("sp_player_esconderse_sinlinterna", 2, 0)):
        for i, a in enumerate(mirror_front(orig, folder, n, shift)):
            save(folder, i, a)
            if True:
                s = lowest_skin(a, 24, 32)
                if s: table[f"{folder}_{i}"] = (s[0] - 1, s[1] + 1)

    if hands_out:
        keep = {}
        with open(hands_out, encoding="utf-8") as fh:
            header = []
            for line in fh:
                t = line.split()
                if line.startswith("#") or len(t) < 3:
                    header.append(line.rstrip("\n"))
                else:
                    keep[t[0]] = (t[1], t[2])
        for k, (x, y) in table.items():
            keep[k] = (str(x), str(y))
        with open(hands_out, "w", encoding="utf-8", newline="\n") as fh:
            fh.write("\n".join(header) + "\n")
            for k in sorted(keep):
                fh.write(f"{k} {keep[k][0]} {keep[k][1]}\n")
    for k in sorted(table):
        print(k, table[k])


if __name__ == "__main__":
    main()
