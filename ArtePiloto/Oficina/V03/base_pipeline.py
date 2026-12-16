"""
Oficina V02 - adaptación conservadora a rejilla de píxeles a partir del ORIGINAL (2816 x 1536).

Ningún paso dibuja formas nuevas: todos los colores de salida son colores del original (o, si se activa
la paleta, el representante más cercano de un grupo de colores casi idénticos del original).

Pasos (por bloque de N x N píxeles del original = 1 píxel lógico):
  1. Representante del bloque = medoide (el píxel real del bloque más parecido al resto). No promedia:
     no inventa tonos intermedios ni emborrona bordes.
  2. Modo adaptativo: si el bloque tiene un detalle fino fuerte (dispersión alta), se conservan sus
     píxeles originales en lugar de unificarlo (solo en la variante "suave").
  3. Limpieza de antialiasing irregular a resolución lógica: un píxel que es una mezcla intermedia entre
     dos vecinos opuestos muy distintos se asigna al lado más cercano (borde nítido).
  4. Limpieza de píxeles sueltos: un píxel aislado rodeado de un mismo color casi idéntico se iguala.
  5. Paleta opcional: agrupa colores casi idénticos (k-medias en espacio perceptual) para quitar ruido
     cromático sin aplanar materiales.
  6. Vuelta a 2816 x 1536 con vecino más cercano (cada píxel lógico = bloque N x N exacto).
"""
import numpy as np, zlib, struct

W, H = 2816, 1536


def load_raw(path):
    return np.fromfile(path, dtype=np.uint8).reshape(H, W, 3)


def save_png(path, img):
    img = np.ascontiguousarray(img.astype(np.uint8))
    h, w, _ = img.shape
    raw = np.zeros((h, w * 3 + 1), np.uint8)
    # filtro "Sub" por fila (mejor compresión, sin pérdida)
    sub = img.reshape(h, w * 3).astype(np.int16)
    sub[:, 3:] = (sub[:, 3:] - img.reshape(h, w * 3)[:, :-3].astype(np.int16)) % 256
    raw[:, 0] = 1
    raw[:, 1:] = sub.astype(np.uint8)

    def chunk(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    data = (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(raw.tobytes(), 9)) + chunk(b'IEND', b''))
    open(path, 'wb').write(data)


def perceptual(img):
    """Espacio aproximadamente uniforme (pesos de luminancia) para medir distancias."""
    f = img.astype(np.float32)
    return f * np.array([0.30, 0.59, 0.11], np.float32) ** 0.5 * 1.7


def blocks(img, n):
    h, w, _ = img.shape
    b = img[:h - h % n, :w - w % n].reshape(h // n, n, w // n, n, 3).transpose(0, 2, 1, 3, 4).reshape(h // n, w // n, n * n, 3)
    return b


def medoid(img, n, tie_dark=0.0):
    b = blocks(img, n)
    p = perceptual(b)
    d = np.sqrt(((p[:, :, :, None, :] - p[:, :, None, :, :]) ** 2).sum(-1))   # distancias entre los n*n píxeles
    cost = d.sum(-1)
    if tie_dark:
        # desempate coherente: en bloques partidos por un borde (2 claros + 2 oscuros) gana siempre el oscuro,
        # así las juntas y contornos de 1 px quedan como líneas continuas de 1 píxel lógico, no punteadas
        cost = cost + tie_dark * p.sum(-1)
    idx = cost.argmin(-1)
    rep = np.take_along_axis(b, idx[:, :, None, None], 2)[:, :, 0]
    spread = np.take_along_axis(d, idx[:, :, None, None], 2)[:, :, 0].max(-1)   # máx. distancia al medoide
    return rep, spread


def snap_antialias(lg, strength=0.25, edge=40.0):
    """Píxel intermedio entre dos vecinos opuestos muy distintos -> pasa al vecino más cercano."""
    out = lg.copy()
    P = perceptual(lg)
    h, w, _ = lg.shape
    for (dy, dx) in ((0, 1), (1, 0), (1, 1), (1, -1)):
        A = np.roll(P, (dy, dx), (0, 1)); B = np.roll(P, (-dy, -dx), (0, 1))
        Ai = np.roll(lg, (dy, dx), (0, 1)); Bi = np.roll(lg, (-dy, -dx), (0, 1))
        ab = B - A
        L2 = (ab ** 2).sum(-1)
        t = ((P - A) * ab).sum(-1) / np.maximum(L2, 1e-6)
        proj = A + t[..., None] * ab
        off = np.sqrt(((P - proj) ** 2).sum(-1))
        cond = (np.sqrt(L2) > edge) & (t > strength) & (t < 1 - strength) & (off < np.sqrt(L2) * 0.18)
        cond[[0, -1], :] = False; cond[:, [0, -1]] = False
        nearA = t < 0.5
        out = np.where((cond & nearA)[..., None], Ai, out)
        out = np.where((cond & ~nearA)[..., None], Bi, out)
    return out


def clean_isolated(lg, tol=10.0, diff=18.0):
    """Píxel distinto de sus 4 vecinos, que entre sí son casi iguales -> toma el color de los vecinos."""
    P = perceptual(lg)
    nb = [np.roll(P, s, a) for s, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))]
    nbi = [np.roll(lg, s, a) for s, a in ((1, 0), (-1, 0), (1, 1), (-1, 1))]
    same = np.ones(lg.shape[:2], bool)
    for k in range(1, 4):
        same &= np.sqrt(((nb[k] - nb[0]) ** 2).sum(-1)) < tol
    far = np.sqrt(((P - nb[0]) ** 2).sum(-1)) > diff
    m = same & far
    m[[0, -1], :] = False; m[:, [0, -1]] = False
    out = lg.copy(); out[m] = nbi[0][m]
    return out, int(m.sum())


def palette(lg, k, seed=1, iters=12):
    """k-medias en espacio perceptual; el representante de cada grupo es el color REAL más cercano al centro."""
    flat = lg.reshape(-1, 3)
    uniq, inv = np.unique(flat, axis=0, return_inverse=True)
    inv = inv.reshape(-1)
    cnt = np.bincount(inv)
    P = perceptual(uniq)
    rng = np.random.default_rng(seed)
    C = P[rng.choice(len(P), k, replace=False, p=cnt / cnt.sum())]
    for _ in range(iters):
        lab = np.empty(len(P), np.int32)
        for s in range(0, len(P), 2000):
            lab[s:s + 2000] = ((P[s:s + 2000, None, :] - C[None]) ** 2).sum(-1).argmin(1)
        for j in range(k):
            m = lab == j
            if m.any():
                C[j] = (P[m] * cnt[m, None]).sum(0) / cnt[m].sum()
    reps = np.zeros((k, 3), np.uint8)
    for j in range(k):
        m = np.where(lab == j)[0]
        if len(m):
            reps[j] = uniq[m[((P[m] - C[j]) ** 2).sum(-1).argmin()]]
    return reps[lab][inv].reshape(lg.shape)


def upscale(lg, n):
    return np.repeat(np.repeat(lg, n, 0), n, 1)


def process(img, n=2, adaptive=None, aa=True, iso=True, k=None, tie_dark=0.0):
    """Devuelve (imagen N veces ampliada, dict de estadísticas)."""
    rep, spread = medoid(img, n, tie_dark)
    lg = rep
    st = {}
    if aa:
        lg = snap_antialias(lg)
    if iso:
        lg, st['aislados'] = clean_isolated(lg)
    if k:
        lg = palette(lg, k)
    out = upscale(lg, n)
    hh, ww = out.shape[:2]
    full = img.copy()
    full[:hh, :ww] = out
    if adaptive is not None:
        keep = upscale((spread > adaptive)[..., None], n)[..., 0]
        full[:hh, :ww][keep] = img[:hh, :ww][keep]
        st['bloques_conservados_pct'] = round(100 * float((spread > adaptive).mean()), 1)
    return full, lg, st
