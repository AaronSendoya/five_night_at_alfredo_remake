"""Compone comparacion_original_vs_v02 (sin etiquetas; las etiquetas se añaden después sin antialiasing).
Uso (desde ArtePiloto/Oficina/V02): python 04_comparativas/generar_comparacion.py <raw del original>"""
import sys, os, json, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '02_master'))
from v02_pipeline import load_raw, save_png, upscale
o = load_raw(sys.argv[1]); v = np.load('02_master/v02_final_2816x1536.npy')
GAP, BAND, BG = 40, 110, (14, 14, 16)
W = 2816 * 2 + GAP
def band(h=BAND): return np.full((h, W, 3), BG, np.uint8)
rows, labels = [band()], []
labels.append(('ORIGINAL', 20, 20)); labels.append(('V02', 2816 + GAP + 20, 20))
rows.append(np.concatenate([o, np.full((1536, GAP, 3), BG, np.uint8), v], 1))
y = BAND + 1536
CROPS = [('ESCRITORIO Y MONITORES', 1240, 280, 938, 400), ('BALDOSAS', 500, 820, 938, 300),
         ('PAREDES Y CARTELES', 180, 200, 938, 360), ('SILLA Y MOBILIARIO', 1440, 640, 938, 520),
         ('LITERAS Y TAQUILLAS', 120, 300, 938, 640)]
for name, x0, y0, w, h in CROPS:
    rows.append(band()); labels.append((f'{name} - ORIGINAL (x3)', 20, y + 20)); labels.append((f'{name} - V02 (x3)', 2816 + GAP + 20, y + 20))
    a = upscale(o[y0:y0 + h, x0:x0 + w], 3); b = upscale(v[y0:y0 + h, x0:x0 + w], 3)
    pad = lambda im: np.concatenate([im, np.full((im.shape[0], 2816 - im.shape[1], 3), BG, np.uint8)], 1)
    rows.append(np.concatenate([pad(a), np.full((a.shape[0], GAP, 3), BG, np.uint8), pad(b)], 1))
    y += BAND + a.shape[0]
save_png('04_comparativas/_comparacion_sin_etiquetas.png', np.concatenate(rows, 0))
json.dump(labels, open('04_comparativas/_etiquetas.json', 'w'))
print('ok', y)
