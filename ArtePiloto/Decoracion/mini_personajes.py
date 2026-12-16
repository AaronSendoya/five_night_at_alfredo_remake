"""Versiones mini (pixel art) de los personajes originales para la foto y los peluches.
Reducción por moda de color sobre el sprite original (solo colores del propio sprite), contorno negro como el original."""
import collections
from _base import read_rgba, CHARS
import os

def mini(name, th, frame=0, keep_dark_feature=True, crop=1.0):
    src = read_rgba(os.path.join(CHARS, name, f'{name}_{frame}.png'))
    ys = [y for y, r in enumerate(src) if any(c[3] > 128 for c in r)]
    xs = [x for x in range(len(src[0])) if any(src[y][x][3] > 128 for y in range(len(src)))]
    y0, y1, x0, x1 = ys[0], ys[-1] + 1, xs[0], xs[-1] + 1
    y1 = y0 + max(1, int((y1 - y0) * crop))          # busto: solo la parte superior
    s = (y1 - y0) / th
    tw = max(1, round((x1 - x0) / s))
    out = [[None] * tw for _ in range(th)]
    for j in range(th):
        for i in range(tw):
            sx0, sx1 = x0 + int(i * s), x0 + max(int(i * s) + 1, int((i + 1) * s))
            sy0, sy1 = y0 + int(j * s), y0 + max(int(j * s) + 1, int((j + 1) * s))
            cells = [src[y][x] for y in range(sy0, min(sy1, y1)) for x in range(sx0, min(sx1, x1))]
            op = [c for c in cells if c[3] > 128]
            if len(op) < len(cells) * 0.45: continue
            bright = [c for c in op if sum(c[:3]) > 60]
            # rasgos pequeños muy distintivos (ojos claros) ganan aunque sean minoría
            vivid = [c for c in bright if max(c[:3]) > 200 and (max(c[:3]) - min(c[:3]) > 90 or min(c[:3]) > 200)]
            pool = vivid if keep_dark_feature and vivid and len(vivid) * 4 >= len(bright) else (bright or op)
            out[j][i] = collections.Counter(c[:3] for c in pool).most_common(1)[0][0] + (255,)
    # contorno negro exterior (como los sprites originales), recortando al borde
    res = [[None] * (tw + 2) for _ in range(th + 2)]
    for j in range(th):
        for i in range(tw): res[j + 1][i + 1] = out[j][i]
    add = []
    for j in range(th + 2):
        for i in range(tw + 2):
            if res[j][i] is None and any(0 <= j + dy < th + 2 and 0 <= i + dx < tw + 2 and res[j + dy][i + dx] not in (None,) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                add.append((i, j))
    for i, j in add: res[j][i] = (0, 0, 0, 255)
    return res
