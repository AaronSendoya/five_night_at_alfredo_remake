"""Vista de espaldas del jugador, hecha a partir de la de frente (que ya está corregida).

Uso: python generar_espalda.py
Para cada cuadro de frente: se refleja (la mano de la linterna queda a la izquierda, como en la tabla de manos) y
  - la cara (filas 16-21) pasa a ser pelo: se copia la textura del pelo de 8 filas más arriba
  - mentón y cuello (filas 22-24): nuca de pelo, una franja de cuello en sombra y el borde de la camisa
  - el escote en V de la camisa (filas 24-28, centro) se vuelve espalda lisa con costura de hombros
  - las punteras blancas de los zapatos pasan a talones grises
Escribe sp_player_{caminar,correr}_atras[_sinlinterna] y sp_player_reposo_atras, y actualiza sus puños en
Data/manos_jugador.txt (reflejo del puño de frente). Copia de seguridad de lo anterior en originales/espalda_v1/.
"""
import shutil
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CH = ROOT / "Assets/_Game/Art/Characters"
MANOS = ROOT / "Assets/_Game/Data/manos_jugador.txt"
BACKUP = Path(__file__).resolve().parent / "originales/espalda_v1"

SKIN = {(249, 213, 186), (228, 164, 124), (250, 236, 231), (204, 134, 101), (153, 66, 60)}
EYES = {(87, 206, 228), (242, 247, 248), (86, 134, 174), (42, 60, 73), (11, 43, 40), (27, 85, 2), (19, 69, 7)}
HAIR_OUT = (16, 20, 20)
NECK, NECK_SH = (204, 134, 101), (153, 66, 60)
SHIRT, SHIRT_DK, SHIRT_EDGE = (60, 73, 173), (50, 45, 106), (24, 7, 22)
SHOE_TOP, SHOE_WHITE, SHOE_GRAY = (214, 225, 211), (255, 255, 255), (129, 139, 139)

# Atrás <- frente
SETS = [("sp_player_caminar_atras_sinlinterna", "sp_player_caminar_frente_sinlinterna"),
        ("sp_player_caminar_atras", "sp_player_caminar_frente_sinlinterna"),
        ("sp_player_correr_atras_sinlinterna", "sp_player_correr_frente_sinlinterna"),
        ("sp_player_correr_atras", "sp_player_correr_frente_sinlinterna"),
        ("sp_player_reposo_atras", "sp_player_reposo_frente")]


def rgb(p):
    return tuple(int(v) for v in p[:3])


def back(front):
    a = np.asarray(front.transpose(Image.FLIP_LEFT_RIGHT).convert("RGBA")).copy()
    H, W = a.shape[:2]
    # Desplazamiento vertical del cuadro (al caminar el cuerpo sube y baja): fila de arriba del pelo.
    top = next(y for y in range(H) if a[y, :, 3].any())
    o = top - 2
    # 1. Flequillo y cara -> pelo de la nuca: mechones verticales tomados del centro del pelo (filas 8-12),
    #    sin repetir el borde del flequillo, y cada vez más oscuros hacia abajo.
    hair = [rgb(a[y, x]) for y in range(8 + o, 13 + o) for x in range(9, 23) if a[y, x, 3]]
    dark = {(49, 49, 62): (28, 34, 34), (74, 80, 87): (49, 49, 62), (28, 34, 34): (16, 20, 20), (16, 20, 20): (16, 20, 20)}
    for y in range(13 + o, 22 + o):
        row = [x for x in range(W) if a[y, x, 3]]
        inner = [x for x in row if 7 <= x <= 24]
        if not inner: continue
        x0, x1 = min(inner), max(inner)
        for x in range(x0, x1 + 1):
            c = rgb(a[y, x])
            if c in SKIN - {(204, 134, 101), (153, 66, 60)} and (x < 8 or x > 23): continue   # orejas
            if x in (x0, x1): a[y, x, :3] = (8, 10, 10); continue
            k = 8 + o + (y - 13 - o) % 4 + (1 if (x + y) % 5 == 0 else 0)
            src = a[k, x]
            col = rgb(src) if src[3] and rgb(src) != (8, 10, 10) else (49, 49, 62)
            if y >= 19 + o: col = dark.get(col, col)
            if y == 21 + o and (x - x0) % 3 == 1: col = (8, 10, 10)            # puntas de la nuca
            a[y, x, :3] = col
            a[y, x, 3] = 255
    # 2. Nuca, cuello y borde de la camisa.
    for x in range(7, 25):
        if a[22 + o, x, 3] and rgb(a[22 + o, x]) in SKIN | EYES:
            a[22 + o, x, :3] = a[14 + o, x, :3] if a[14 + o, x, 3] else HAIR_OUT
        if a[23 + o, x, 3] and rgb(a[23 + o, x]) in SKIN:
            a[23 + o, x, :3] = NECK if 13 <= x <= 18 else HAIR_OUT
        if a[24 + o, x, 3] and rgb(a[24 + o, x]) in SKIN:
            a[24 + o, x, :3] = NECK_SH if 14 <= x <= 17 else SHIRT_EDGE
    # 3. Escote en V -> espalda lisa (costura de hombros en la fila 26).
    for y in range(25 + o, 29 + o):
        for x in range(9, 23):
            if not a[y, x, 3]: continue
            c = rgb(a[y, x])
            if c in SKIN or c in {(28, 34, 34), (24, 7, 22), (50, 45, 106), (16, 20, 20)}:
                a[y, x, :3] = SHIRT_EDGE if y == 25 + o else SHIRT_DK if y == 26 + o else SHIRT
    # 4. Zapatos: de espaldas se ven los talones, sin punteras blancas.
    for y in range(42 + o, H):
        for x in range(W):
            if a[y, x, 3] and (rgb(a[y, x]) in (SHOE_TOP, SHOE_WHITE) or sum(rgb(a[y, x])) > 420):
                a[y, x, :3] = SHOE_GRAY
    return Image.fromarray(a, "RGBA")


def main():
    BACKUP.mkdir(parents=True, exist_ok=True)
    table = {}
    lines = MANOS.read_text(encoding="utf-8").splitlines()
    for l in lines:
        p = l.split()
        if len(p) == 3 and not l.startswith("#"): table[p[0]] = (int(p[1]), int(p[2]))
    for dst, src in SETS:
        d = CH / dst
        if not (BACKUP / dst).exists() and d.exists(): shutil.copytree(d, BACKUP / dst)
        i = 0
        while (CH / src / f"{src}_{i}.png").exists():
            back(Image.open(CH / src / f"{src}_{i}.png")).save(d / f"{dst}_{i}.png")
            f = table.get(f"{src}_{i}")
            if f is not None and f"{dst}_{i}" in table: table[f"{dst}_{i}"] = (32 - f[0], f[1])
            i += 1
        print(dst, i, "cuadros")
    out = []
    for l in lines:
        p = l.split()
        if len(p) == 3 and not l.startswith("#") and p[0] in table:
            out.append(f"{p[0]} {table[p[0]][0]} {table[p[0]][1]}")
        else:
            out.append(l)
    MANOS.write_text("\n".join(out) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
