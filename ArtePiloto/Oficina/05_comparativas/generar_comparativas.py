"""
Comparativas antes/después y métricas de la v01.
Uso (desde ArtePiloto/Oficina): python 05_comparativas/generar_comparativas.py <carpeta_con_c_orig_*.png>
Las imágenes c_orig_* son el original redimensionado (bicúbico para lado a lado y recorte; vecino más
cercano para la vista a escala de juego, igual que el filtro Point de Unity al reducir).
"""
import os, sys, json, hashlib
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
sys.path.insert(0, os.path.join(ROOT, '03_master'))
from pxio import read_png, write_png

SRC = sys.argv[1]
GAP, BG = 16, (10, 10, 12)


def scale(px, s):
    return [[c for c in row for _ in range(s)] for row in px for _ in range(s)]


def crop(px, x0, y0, x1, y1):
    return [row[x0:x1] for row in px[y0:y1]]


def side(a, b, vertical=False):
    if vertical:
        w = max(len(a[0]), len(b[0]))
        pad = lambda img: [row + [BG] * (w - len(row)) for row in img]
        return pad(a) + [[BG] * w for _ in range(GAP)] + pad(b)
    h = max(len(a), len(b))
    pad = lambda img: img + [[BG] * len(img[0]) for _ in range(h - len(img))]
    a, b = pad(a), pad(b)
    return [ra + [BG] * GAP + rb for ra, rb in zip(a, b)]


_, _, new = read_png(os.path.join(ROOT, '04_export', 'sp_fondo_oficina_px_v01.png'))
_, _, o_full = read_png(os.path.join(SRC, 'c_orig_full.png'))
_, _, o_desk = read_png(os.path.join(SRC, 'c_orig_desk.png'))
_, _, o_game = read_png(os.path.join(SRC, 'c_orig_game.png'))

write_png(os.path.join(HERE, 'v01_resolucion_logica_x1.png'), new)
write_png(os.path.join(HERE, 'v01_ampliada_x3_vecino.png'), scale(new, 3))
write_png(os.path.join(HERE, 'comparacion_original_vs_v01.png'), side(o_full, scale(new, 2), vertical=True))
write_png(os.path.join(HERE, 'comparacion_escala_juego_1080p.png'), side(o_game, scale(crop(new, 76, 24, 704, 377), 3), vertical=True))
write_png(os.path.join(HERE, 'recorte_escritorio_monitores_x6.png'), side(o_desk, scale(crop(new, 330, 80, 530, 300), 6)))

# ---------------- métricas ----------------
W, H = len(new[0]), len(new)
cols = {}
for row in new:
    for c in row:
        cols[c] = cols.get(c, 0) + 1
orphans = 0
for y in range(H):
    for x in range(W):
        c = new[y][x]
        if not any(0 <= x + dx < W and 0 <= y + dy < H and new[y + dy][x + dx] == c for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            orphans += 1
runs, n = 0, 0
for row in new:
    r = 1
    for x in range(1, W):
        if row[x] == row[x - 1]:
            r += 1
        else:
            runs += r; n += 1; r = 1
    runs += r; n += 1
sha = lambda p: hashlib.sha256(open(p, 'rb').read()).hexdigest()
m = {
    'resolucion': [W, H], 'colores_unicos': len(cols),
    'huerfanos_pct': round(100 * orphans / (W * H), 2), 'racha_media_horizontal': round(runs / n, 2),
    'sha256_v01': sha(os.path.join(ROOT, '04_export', 'sp_fondo_oficina_px_v01.png')),
    'sha256_original_copia': sha(os.path.join(ROOT, '00_original', 'sp_fondo_camaras_0.png')),
}
json.dump(m, open(os.path.join(HERE, 'metricas_v01.json'), 'w'), indent=1)
print(json.dumps(m, indent=1))
