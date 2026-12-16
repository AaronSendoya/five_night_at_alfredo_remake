"""Genera la V02 completa. Uso (desde ArtePiloto/Oficina/V02): python 02_master/generar_v02.py <raw del original>"""
import sys, os, json, time, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from v02_pipeline import load_raw, save_png, process
PARAMS = dict(n=2, tie_dark=0.05, aa=False, iso=True, k=2048)
t = time.time()
img = load_raw(sys.argv[1])
out, lg, st = process(img, **PARAMS)
np.save('02_master/v02_logico_1408x768.npy', lg)
save_png('02_master/v02_base_automatica.png', out)
st.update(params=PARAMS, segundos=round(time.time() - t, 1), colores=int(len(np.unique(out.reshape(-1, 3), axis=0))))
json.dump(st, open('02_master/v02_base_estadisticas.json', 'w'), indent=1)
print(st)
