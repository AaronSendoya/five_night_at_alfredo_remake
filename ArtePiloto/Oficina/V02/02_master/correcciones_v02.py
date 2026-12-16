"""
Correcciones selectivas sobre la base automática (capa independiente).
Cabeceras rojas "WARNING": el desempate hacia el oscuro afinaba las letras claras; aquí se reprocesan solo
esos rectángulos con el desempate hacia el claro y se ajustan a la paleta de la V02.
Uso (desde ArtePiloto/Oficina/V02): python 02_master/correcciones_v02.py <raw del original>
"""
import sys, os, json, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from v02_pipeline import load_raw, save_png, medoid, upscale, perceptual

RECTS = {   # x0, y0, x1, y1 en px del original (pares, alineados a la rejilla 2x2)
    'cabecera_cartel_izquierdo': (208, 248, 340, 296),
    # (el cartel de radiación NO se corrige: letras oscuras sobre naranja, el desempate oscuro ya acierta)
    'cabecera_cartel_derecho': (1924, 228, 2044, 268),
}
o = load_raw(sys.argv[1])
lg = np.load('02_master/v02_logico_1408x768.npy')
pal = np.unique(lg.reshape(-1, 3), axis=0)
Pp = perceptual(pal)
base = upscale(lg, 2)
corr = np.zeros(base.shape[:2] + (4,), np.uint8)       # capa RGBA: solo píxeles cambiados
final = base.copy()
log = {}
for name, (x0, y0, x1, y1) in RECTS.items():
    rep, _ = medoid(o[y0:y1, x0:x1], 2, tie_dark=-0.05)
    P = perceptual(rep).reshape(-1, 3)
    idx = ((P[:, None, :] - Pp[None]) ** 2).sum(-1).argmin(1)
    rep = pal[idx].reshape(rep.shape)
    up = upscale(rep, 2)
    changed = (up != final[y0:y1, x0:x1]).any(-1)
    final[y0:y1, x0:x1] = up
    corr[y0:y1, x0:x1][changed] = np.concatenate([up[changed], np.full((changed.sum(), 1), 255, np.uint8)], 1)
    log[name] = {'rect': [x0, y0, x1, y1], 'pixeles_cambiados': int(changed.sum())}
np.save('02_master/v02_final_2816x1536.npy', final)
import zlib, struct
def save_rgba(path, img):
    h, w, _ = img.shape
    raw = np.zeros((h, w * 4 + 1), np.uint8); raw[:, 1:] = img.reshape(h, w * 4)
    ch = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw.tobytes(), 9)) + ch(b'IEND', b''))
os.makedirs('02_master/capas', exist_ok=True)
save_rgba('02_master/capas/02_correcciones_selectivas.png', corr)
save_png('02_master/capas/01_base_rejilla_2x2.png', base)
save_png('02_master/capas/00_original_referencia.png', o)
save_png('03_export/sp_fondo_oficina_px_v02.png', final)
json.dump(log, open('02_master/correcciones_v02.json', 'w'), indent=1)
print(log)
