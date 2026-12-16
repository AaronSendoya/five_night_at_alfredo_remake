"""V03: rejilla 2x2 (medoide, desempate oscuro) + organización de tonos por agrupamiento local con borde preservado.
Uso (desde ArtePiloto/Oficina/V03): python v03.py <raw original> [pruebas]"""
import sys, os, json, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base_pipeline import load_raw, save_png, medoid, upscale, perceptual

def organizar(lg, t, iters=2):
    """Cada píxel toma el color más frecuente entre sus vecinos 3x3 PARECIDOS (distancia < t). Los bordes
    (diferencias > t) no se cruzan: la suciedad, contornos y contenidos de pantalla se conservan; el ruido
    de tono dentro de un mismo material se agrupa en manchas de píxeles coherentes."""
    out = lg.copy(); h, w, _ = lg.shape
    for _ in range(iters):
        P = perceptual(out)
        key = (out[..., 0].astype(np.int64) << 16) | (out[..., 1].astype(np.int64) << 8) | out[..., 2]
        offs = [(dy, dx) for dy in (-1, 0, 1) for dx in (-1, 0, 1)]
        nk = np.stack([np.roll(key, (dy, dx), (0, 1)) for dy, dx in offs])          # 9 x h x w
        near = np.stack([np.sqrt(((np.roll(P, (dy, dx), (0, 1)) - P) ** 2).sum(-1)) < t for dy, dx in offs])
        votes = np.zeros((9, h, w), np.int16)
        for i in range(9):
            votes[i] = (near & (nk == nk[i]) & near[i]).sum(0)
        votes[~near] = -1
        best = votes.argmax(0)
        bk = np.take_along_axis(nk, best[None], 0)[0]
        cur_votes = votes[4]
        change = np.take_along_axis(votes, best[None], 0)[0] > cur_votes          # solo si la mayoría es clara
        nkey = np.where(change, bk, key)
        out = np.stack([(nkey >> 16) & 255, (nkey >> 8) & 255, nkey & 255], -1).astype(np.uint8)
        out[[0, -1], :] = lg[[0, -1], :]; out[:, [0, -1]] = lg[:, [0, -1]]
    return out

o = load_raw(sys.argv[1])
if len(sys.argv) > 2:
    CROPS = {'escritorio': (1296, 240, 840, 600), 'pared_carteles': (180, 200, 840, 480), 'baldosas': (420, 780, 840, 540)}
    tiles = {}
    for c, (x, y, w, h) in CROPS.items():
        lg, _ = medoid(o[y:y + h, x:x + w], 2, 0.05)
        row = [o[y:y + h, x:x + w], upscale(lg, 2)] + [upscale(organizar(lg, t), 2) for t in (8, 14, 22)]
        sub = [upscale(r[h // 4:h // 4 + 260, w // 4:w // 4 + 420], 2) for r in row]
        g = np.full((520, 10, 3), 255, np.uint8)
        save_png(f'pruebas/prueba_{c}.png', np.concatenate(sum([[s, g] for s in sub], [])[:-1], 1))
    print('orden: original | rejilla 2x2 | t8 | t14 | t22')
else:
    t = float(os.environ.get('V03_T', 14))
    lg, _ = medoid(o, 2, 0.05)
    org = organizar(lg, t)
    # cabeceras "WARNING" de letra clara: desempate hacia el claro y sin agrupar (conserva las letras)
    lt, _ = medoid(o, 2, -0.05)
    for x0, y0, x1, y1 in ((208, 248, 340, 296), (1924, 228, 2044, 268)):
        org[y0 // 2:y1 // 2, x0 // 2:x1 // 2] = lt[y0 // 2:y1 // 2, x0 // 2:x1 // 2]
    save_png('capas/02_tonos_organizados_y_correcciones.png', upscale(org, 2))
    final = upscale(org, 2)
    save_png('capas/01_rejilla_2x2.png', upscale(lg, 2))
    save_png('sp_fondo_oficina_px_v03.png', final)
    np.save('_final.npy', final)
    print('ok t=', t)
