"""Pruebas de intensidad sobre 3 recortes del original. Uso: python 01_pruebas/pruebas_intensidad.py <raw>"""
import sys, os, json, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', '02_master'))
from v02_pipeline import load_raw, save_png, process, upscale
img = load_raw(sys.argv[1])
CROPS = {'escritorio_monitores': (1296, 240, 840, 600), 'pared_taquillas': (180, 180, 840, 540), 'suelo_baldosas': (420, 780, 840, 540)}
VAR = {'B_media_2x2': dict(n=2), 'E_2x2_desempate_oscuro': dict(n=2, tie_dark=0.05, aa=False),
       'F_2x2_desempate_oscuro_aa': dict(n=2, tie_dark=0.05), 'G_2x2_desempate_paleta1024': dict(n=2, tie_dark=0.05, aa=False, k=1024)}
if len(sys.argv) > 2 and sys.argv[2] == 'ronda1':
    VAR = {'A_suave_2x2_adaptativa': dict(n=2, adaptive=40.0, aa=False), 'B_media_2x2': dict(n=2),
           'C_media_2x2_paleta512': dict(n=2, k=512), 'D_fuerte_3x3_paleta256': dict(n=3, k=256)}
stats = {}
for cname, (x, y, w, h) in CROPS.items():
    c = img[y:y + h, x:x + w]
    tiles = [c]
    for vname, kw in VAR.items():
        out, lg, st = process(c, **kw)
        st['colores'] = int(len(np.unique(out.reshape(-1, 3), axis=0)))
        stats[f'{cname}/{vname}'] = st
        save_png(f'01_pruebas/{cname}__{vname}.png', out)
        tiles.append(out)
    # lámina: zona central ampliada x2 de cada variante (original + 4), 2 filas x 3 columnas
    sub = [upscale(t[h // 4:h // 4 + 300, w // 4:w // 4 + 420], 2) for t in tiles] + [np.full((600, 840, 3), 12, np.uint8)]
    gap = np.full((600, 12, 3), 12, np.uint8); hg = np.full((12, 840 * 3 + 24, 3), 12, np.uint8)
    rows = [np.concatenate([sub[i], gap, sub[i + 1], gap, sub[i + 2]], 1) for i in (0, 3)]
    save_png(f'01_pruebas/lamina_{"r1_" if len(sys.argv) > 2 else "r2_"}{cname}.png', np.concatenate([rows[0], hg, rows[1]], 0))
    stats[f'{cname}/original_colores'] = int(len(np.unique(c.reshape(-1, 3), axis=0)))
json.dump(stats, open(f'01_pruebas/estadisticas_pruebas_{"r1" if len(sys.argv) > 2 else "r2"}.json', 'w'), indent=1)
print(json.dumps(stats, indent=0))
