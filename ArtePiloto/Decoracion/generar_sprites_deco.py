"""
Sprites decorativos (pixel art) para la ambientación de las salas.
Salida: Assets/_Game/Art/Props/sp_deco_<nombre>/sp_deco_<nombre>_<n>.png  (RGBA, fondo transparente)
Uso (desde la raíz del proyecto): python ArtePiloto/Decoracion/generar_sprites_deco.py

Estilo: contorno oscuro casi negro, 3-4 tonos por material, desgaste por píxeles sueltos, sin antialiasing.
La foto grupal y los peluches reutilizan los sprites originales de los personajes (sin redibujarlos).
"""
import os, struct, zlib, random

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
PROPS = os.path.join(ROOT, 'Assets', '_Game', 'Art', 'Props')
CHARS = os.path.join(ROOT, 'Assets', '_Game', 'Art', 'Characters')

# ---------------------------------------------------------------- PNG RGBA
def read_rgba(path):
    d = open(path, 'rb').read(); pos = 8; idat = b''
    while pos < len(d):
        n = struct.unpack('>I', d[pos:pos + 4])[0]; t = d[pos + 4:pos + 8]; b = d[pos + 8:pos + 8 + n]
        if t == b'IHDR': w, h, _, ct = struct.unpack('>IIBB', b[:10])
        if t == b'IDAT': idat += b
        pos += 12 + n
    bpp = 4 if ct == 6 else 3; raw = zlib.decompress(idat); st = w * bpp; prev = bytearray(st); i = 0; px = []
    for y in range(h):
        f = raw[i]; i += 1; ln = bytearray(raw[i:i + st]); i += st
        for x in range(st):
            a = ln[x - bpp] if x >= bpp else 0; c = prev[x - bpp] if x >= bpp else 0; b_ = prev[x]
            if f == 1: ln[x] = (ln[x] + a) & 255
            elif f == 2: ln[x] = (ln[x] + b_) & 255
            elif f == 3: ln[x] = (ln[x] + ((a + b_) >> 1)) & 255
            elif f == 4:
                p = a + b_ - c; pa, pb, pc = abs(p - a), abs(p - b_), abs(p - c)
                ln[x] = (ln[x] + (a if pa <= pb and pa <= pc else (b_ if pb <= pc else c))) & 255
        px.append([tuple(ln[x * bpp:x * bpp + bpp]) + (() if bpp == 4 else (255,)) for x in range(w)]); prev = ln
    return px


def write_rgba(path, px):
    h, w = len(px), len(px[0]); raw = b''.join(b'\x00' + bytes(v for c in r for v in (c if c else (0, 0, 0, 0))) for r in px)
    ch = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw, 9)) + ch(b'IEND', b''))


def save(name, frames):
    for i, f in enumerate(frames):
        write_rgba(os.path.join(PROPS, f'sp_deco_{name}', f'sp_deco_{name}_{i}.png'), f.px)


# ---------------------------------------------------------------- lienzo
OUT = (18, 17, 20, 255)
class C:
    def __init__(s, w, h): s.w, s.h = w, h; s.px = [[None] * w for _ in range(h)]
    def set(s, x, y, c):
        if 0 <= x < s.w and 0 <= y < s.h: s.px[y][x] = c if c is None or len(c) == 4 else c + (255,)
    def get(s, x, y): return s.px[y][x] if 0 <= x < s.w and 0 <= y < s.h else None
    def rect(s, x0, y0, x1, y1, c):
        for y in range(y0, y1):
            for x in range(x0, x1): s.set(x, y, c)
    def box(s, x0, y0, x1, y1, c):
        for x in range(x0, x1): s.set(x, y0, c); s.set(x, y1 - 1, c)
        for y in range(y0, y1): s.set(x0, y, c); s.set(x1 - 1, y, c)
    def line(s, x0, y0, x1, y1, c):
        dx, dy = abs(x1 - x0), -abs(y1 - y0); sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1); e = dx + dy
        while True:
            s.set(x0, y0, c)
            if x0 == x1 and y0 == y1: break
            e2 = 2 * e
            if e2 >= dy: e += dy; x0 += sx
            if e2 <= dx: e += dx; y0 += sy
    def pat(s, x, y, rows, cm):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch in cm: s.set(x + i, y + j, cm[ch])
    def outline(s, c=OUT):
        """Contorno exterior de 1 px alrededor de todo lo opaco (estilo de los personajes)."""
        add = []
        for y in range(s.h):
            for x in range(s.w):
                if s.px[y][x] is None and any(s.get(x + dx, y + dy) not in (None,) and s.get(x + dx, y + dy) != c
                                                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    add.append((x, y))
        for x, y in add: s.set(x, y, c)
    def wear(s, seed, amount, dark, light=None, only=None):
        r = random.Random(seed)
        for _ in range(amount):
            x, y = r.randrange(s.w), r.randrange(s.h); c = s.get(x, y)
            if c and c != OUT and (only is None or c[:3] in only):
                s.set(x, y, light if light and r.random() < 0.3 else dark)
    def copy(s):
        n = C(s.w, s.h); n.px = [r[:] for r in s.px]; return n


FONT = {  # 3x5
    'A': ['.X.', 'X.X', 'XXX', 'X.X', 'X.X'], 'B': ['XX.', 'X.X', 'XX.', 'X.X', 'XX.'], 'C': ['.XX', 'X..', 'X..', 'X..', '.XX'],
    'D': ['XX.', 'X.X', 'X.X', 'X.X', 'XX.'], 'E': ['XXX', 'X..', 'XX.', 'X..', 'XXX'], 'F': ['XXX', 'X..', 'XX.', 'X..', 'X..'],
    'G': ['.XX', 'X..', 'X.X', 'X.X', '.XX'], 'H': ['X.X', 'X.X', 'XXX', 'X.X', 'X.X'], 'I': ['X', 'X', 'X', 'X', 'X'],
    'L': ['X..', 'X..', 'X..', 'X..', 'XXX'], 'M': ['X...X', 'XX.XX', 'X.X.X', 'X...X', 'X...X'], 'N': ['X..X', 'XX.X', 'X.XX', 'X..X', 'X..X'],
    'O': ['.X.', 'X.X', 'X.X', 'X.X', '.X.'], 'P': ['XX.', 'X.X', 'XX.', 'X..', 'X..'], 'R': ['XX.', 'X.X', 'XX.', 'X.X', 'X.X'],
    'S': ['.XX', 'X..', '.X.', '..X', 'XX.'], 'T': ['XXX', '.X.', '.X.', '.X.', '.X.'], 'U': ['X.X', 'X.X', 'X.X', 'X.X', 'XXX'],
    'V': ['X.X', 'X.X', 'X.X', 'X.X', '.X.'], 'Y': ['X.X', 'X.X', '.X.', '.X.', '.X.'], 'W': ['X...X', 'X...X', 'X.X.X', 'X.X.X', '.X.X.'],
    '0': ['XXX', 'X.X', 'X.X', 'X.X', 'XXX'], '1': ['.X', 'XX', '.X', '.X', '.X'], '7': ['XXX', '..X', '.X.', '.X.', '.X.'],
    '8': ['XXX', 'X.X', 'XXX', 'X.X', 'XXX'], '9': ['XXX', 'X.X', 'XXX', '..X', 'XXX'], '!': ['X', 'X', 'X', '.', 'X'], ' ': ['.', '.', '.', '.', '.'],
    '-': ['...', '...', 'XXX', '...', '...'], '?': ['XX.', '..X', '.X.', '...', '.X.'],
}
def text_w(t): return sum(len(FONT[ch][0]) + 1 for ch in t) - 1
def text(c, x, y, t, col):
    for ch in t:
        c.pat(x, y, FONT[ch], {'X': col}); x += len(FONT[ch][0]) + 1


def char_frame(name, i=0):
    return read_rgba(os.path.join(CHARS, name, f'{name}_{i}.png'))


def sepia(c, dark=False):
    r, g, b, a = c
    l = (r * 30 + g * 59 + b * 11) // 100
    l = int(l * (0.75 if dark else 1.0))
    return (min(255, l + 38), min(255, l + 26), min(255, l + 10), a)



# ================================================================= V2: densidad del juego (1 px = 4 px de fondo, k = 4)
# Reglas tomadas de los sprites originales: contorno casi negro, sin alfa parcial, 3-4 tonos por material,
# luz desde arriba a la izquierda (borde claro arriba/izquierda, sombra abajo/derecha), sin ruido aleatorio.
K = (10, 10, 12)          # contorno (personajes: negro puro; objetos: 12-22)

def shade_box(c, x0, y0, x1, y1, base, hi, lo):
    c.rect(x0, y0, x1, y1, base)
    c.rect(x0, y0, x1, y0 + 1, hi); c.rect(x0, y0, x0 + 1, y1, hi)
    c.rect(x0, y1 - 1, x1, y1, lo); c.rect(x1 - 1, y0, x1, y1, lo)

def fade(col, amt=0.22, to=(150, 136, 112)):
    return tuple(int(col[i] * (1 - amt) + to[i] * amt) for i in range(3)) + ((col[3],) if len(col) == 4 else ())

def clean_mini(m):
    """Quita píxeles sueltos del interior (como limpiaría un artista) sin tocar contorno ni rasgos vivos."""
    h, w = len(m), len(m[0]); out = [r[:] for r in m]
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            c = m[y][x]
            if c is None or c[:3] == (0, 0, 0) or (max(c[:3]) > 200 and max(c[:3]) - min(c[:3]) > 90): continue
            nb = [m[y + dy][x + dx] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
            nb = [n for n in nb if n and n[:3] != (0, 0, 0)]
            if len(nb) >= 3:
                top = collections.Counter(n[:3] for n in nb).most_common(1)[0]
                if top[1] >= 3 and top[0] != c[:3]: out[y][x] = top[0] + (255,)
    return out

from mini_personajes import mini
import collections
NAMES = ['sp_freddy_caminar_frente', 'sp_chica_caminar_frente', 'sp_bonnie_caminar_frente', 'sp_foxy_caminar_frente', 'sp_springbonnie_caminar_frente']


def blit(c, m, ox, oy, f=None):
    for j, r in enumerate(m):
        for i, p in enumerate(r):
            if p: c.set(ox + i, oy + j, f(p) if f else p)


# ---------------------------------------------------------------- OFICINA
def foto_grupal():
    """Copia fotográfica antigua de la banda (bustos de los sprites originales) en un marco de madera."""
    size = {'sp_freddy_caminar_frente': 12, 'sp_bonnie_caminar_frente': 11, 'sp_chica_caminar_frente': 11, 'sp_foxy_caminar_frente': 10, 'sp_springbonnie_caminar_frente': 10}
    b = {n: clean_mini(mini(n, size[n], crop=0.62)) for n in NAMES}
    W, H = 66, 28
    f = C(W, H)
    shade_box(f, 0, 0, W, H, (92, 62, 38), (128, 92, 56), (58, 38, 24))            # marco
    f.rect(1, 1, W - 1, 2, (146, 108, 66)); f.box(0, 0, W, H, K)
    f.rect(3, 3, W - 3, H - 3, (214, 204, 178))                                    # papel (borde blanco de la copia)
    ix0, iy0, ix1, iy1 = 5, 5, W - 5, H - 5
    f.rect(ix0, iy0, ix1, iy1, (82, 40, 38))                                       # telón al fondo
    for x in range(ix0, ix1, 4): f.rect(x, iy0, x + 2, iy1, (100, 50, 44))
    f.rect(ix0, iy1 - 3, ix1, iy1, (96, 74, 50))                                   # tarima
    cw = {n: len(b[n][0]) for n in NAMES}; iw = ix1 - ix0
    alf = ix0 + (iw - cw['sp_freddy_caminar_frente']) // 2
    pos_back = ((alf - cw['sp_bonnie_caminar_frente'] + 2, 'sp_bonnie_caminar_frente'), (alf + cw['sp_freddy_caminar_frente'] - 2, 'sp_chica_caminar_frente'))
    pos_front = ((ix0, 'sp_foxy_caminar_frente'), (ix1 - cw['sp_springbonnie_caminar_frente'], 'sp_springbonnie_caminar_frente'))
    for x, n in pos_back: blit(f, b[n], x, iy0 + 1, lambda p: fade(p, 0.25))
    blit(f, b['sp_freddy_caminar_frente'], alf, iy0, lambda p: fade(p, 0.2))       # Alfredo al centro, delante de los de atrás
    for x, n in pos_front: blit(f, b[n], x, iy1 - len(b[n]) + 1, lambda p: fade(p, 0.18))
    for y in range(iy0, iy1):                                                      # recorte a la copia (nada fuera del papel)
        for x in (ix0 - 1, ix1):
            f.set(x, y, (214, 204, 178))
    for (x, y) in ((ix0, iy0), (ix1 - 1, iy0), (ix0, iy1 - 1), (ix1 - 1, iy1 - 1)): f.set(x, y, (70, 46, 40))   # viñeteado de esquina
    text(f, alf + (cw['sp_freddy_caminar_frente'] - text_w('87')) // 2, iy1 - 5, '87', (226, 134, 52))   # sello de fecha
    f.line(ix0 + 3, iy0 + 1, ix0 + 6, iy0 + 3, (226, 216, 192)); f.line(ix1 - 9, iy0 + 2, ix1 - 7, iy0 + 1, (226, 216, 192))
    f.rect(W - 6, H - 5, W - 3, H - 3, (182, 172, 146))                            # esquina del papel doblada
    f.set(W // 2, 0, (40, 40, 44))                                                 # clavo
    rayada = f.copy()
    fx = ix1 - cw['sp_springbonnie_caminar_frente']; fy = iy1 - len(b['sp_springbonnie_caminar_frente']) + 1
    for (a, bb, c2, d) in ((0, 1, 7, 6), (1, 7, 9, 1), (3, 0, 5, 9)):
        rayada.line(fx + a, fy + bb, fx + c2, fy + d, (228, 218, 194))
    save('foto_grupal', [f, rayada])

def peluche(name, out, th):
    m = clean_mini(mini(name, th))
    c = C(len(m[0]), len(m)); blit(c, m, 0, 0, lambda p: fade(p, 0.12))
    save(out, [c])


def notas():
    fr = []
    for k, (paper, ink) in enumerate((((206, 178, 64), (66, 54, 30)), ((196, 192, 174), (40, 46, 74)), ((200, 128, 136), (82, 36, 40)))):
        n = C(11, 11); shade_box(n, 0, 0, 11, 11, paper, tuple(min(255, v + 18) for v in paper), tuple(int(v * 0.72) for v in paper))
        for ly, w in ((3, 7), (5, 6), (7, 4)): n.rect(2, ly, 2 + w, ly + 1, ink)
        n.set(5, 0, (170, 30, 30)); n.set(5, 1, (120, 20, 20)); n.outline(K); fr.append(n)
    t = fr[2].copy(); t.line(1, 2, 9, 9, (150, 16, 16)); t.line(1, 9, 9, 2, (150, 16, 16))
    save('nota', fr + [t])

def indicador_rojo():
    c = C(8, 7); shade_box(c, 0, 3, 8, 7, (64, 66, 70), (92, 96, 100), (40, 42, 46))
    c.rect(1, 0, 7, 3, (176, 34, 28)); c.rect(1, 0, 4, 1, (236, 104, 86)); c.set(1, 1, (236, 104, 86))
    for x in (2, 4, 6): c.set(x, 2, (120, 22, 18))                                 # rejilla del piloto
    c.outline(K); save('indicador_rojo', [c])

def aplique():
    c = C(8, 11); c.rect(3, 0, 5, 4, (58, 56, 54)); c.rect(2, 3, 6, 4, (84, 82, 78))
    c.rect(0, 4, 8, 8, (150, 104, 52)); c.rect(1, 4, 7, 7, (230, 190, 110)); c.rect(1, 4, 3, 5, (252, 232, 176))
    c.rect(0, 8, 8, 10, (96, 66, 36)); c.rect(0, 8, 8, 9, (122, 86, 48)); c.outline(K); save('aplique', [c])

def guirnalda():
    W = 120; g = C(W, 14); cols = [(164, 54, 50), (64, 104, 150), (188, 154, 60), (88, 132, 80), (150, 76, 140)]
    for x in range(W):
        g.set(x, int(1 + 3 * (1 - ((x - W / 2) / (W / 2)) ** 2)), (40, 34, 30))
    for k, x in enumerate(range(3, W - 6, 10)):
        y = int(1 + 3 * (1 - ((x + 3 - W / 2) / (W / 2)) ** 2)) + 1; c = cols[k % 5]; d = tuple(int(v * 0.7) for v in c)
        for j in range(7):
            for i in range(j // 2, 7 - j // 2): g.set(x + i, y + j, c if i < 4 else d)
    g.outline(K); save('guirnalda', [g])


def globos():
    fr = []
    for c, d in (((172, 48, 44), (114, 28, 30)), ((62, 100, 158), (36, 60, 104)), ((176, 146, 52), (120, 96, 30))):
        b = C(9, 22)
        for y in range(11):
            for x in range(9):
                if ((x - 4) / 4.3) ** 2 + ((y - 5) / 5.4) ** 2 <= 1: b.set(x, y, c if x < 5 else d)
        b.set(2, 2, (232, 222, 210)); b.set(4, 11, d)
        for y in range(12, 22): b.set(4 + (1 if (y // 3) % 2 else 0), y, (168, 162, 146))
        b.outline(K); fr.append(b)
    z = C(9, 22)
    for y in range(15, 21):
        for x in range(1, 8):
            if ((x - 4) / 3.2) ** 2 + ((y - 18) / 2.6) ** 2 <= 1: z.set(x, y, (122, 36, 34) if x < 5 else (84, 22, 24))
    for y in range(10, 15): z.set(4, y, (150, 144, 130))
    z.outline(K); fr.append(z); save('globo', fr)


def dibujos():
    def hoja():
        h = C(18, 14); shade_box(h, 0, 0, 18, 14, (206, 200, 182), (222, 216, 198), (170, 164, 146)); return h
    a = hoja(); a.pat(2, 3, ['X...X', 'XXXXX', 'X.X.X', 'XXXXX', '.X.X.'], {'X': (116, 74, 38)})
    a.pat(9, 5, ['.X.', 'XXX', 'X.X'], {'X': (52, 80, 160)}); a.pat(13, 1, ['.X.', 'XXX', '.X.'], {'X': (206, 168, 40)}); a.rect(1, 11, 17, 12, (70, 140, 60))
    b = hoja()
    for k, col in enumerate(((116, 74, 38), (196, 162, 50), (92, 82, 170), (164, 62, 40))):
        b.pat(1 + k * 4, 3, ['X.X', 'XXX', '.X.', 'X.X'], {'X': col})
    b.rect(1, 10, 17, 11, (160, 40, 40))
    c = hoja(); c.px = [r[:] for r in a.px]
    for (x0, y0, x1, y1) in ((2, 2, 15, 9), (3, 9, 14, 3), (5, 2, 7, 10), (11, 3, 13, 9)): c.line(x0, y0, x1, y1, (24, 22, 24))
    text(c, 2, 8, 'HELP', (156, 20, 20))
    for f in (a, b, c): f.set(8, 0, (150, 30, 30)); f.outline(K)
    save('dibujo', [a, b, c])


# ---------------------------------------------------------------- ESCENARIO
def cable_escenario():
    c = C(52, 12); pts = [(0, 3), (8, 6), (17, 8), (26, 6), (35, 9), (44, 6), (51, 7)]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]): c.line(x0, y0, x1, y1, (34, 32, 36)); c.line(x0, y0 + 1, x1, y1 + 1, K)
    c.rect(14, 6, 18, 10, (198, 178, 72)); c.rect(14, 6, 18, 7, (220, 200, 100)); save('cable_escenario', [c])


def setlist():
    s = C(11, 14); shade_box(s, 0, 0, 11, 14, (202, 196, 178), (220, 214, 196), (168, 162, 144))
    s.rect(1, 1, 10, 3, (196, 176, 70))
    for ly, w in ((5, 7), (7, 6), (9, 7), (11, 5)): s.rect(2, ly, 2 + w, ly + 1, (50, 46, 62))
    s.set(9, 11, (156, 30, 30)); s.outline(K); save('setlist', [s])

def estrella():
    import math
    st = C(13, 13)
    pts = [(6 + (6 if i % 2 == 0 else 2.6) * math.sin(i * math.pi / 5), 6.3 - (6 if i % 2 == 0 else 2.6) * math.cos(i * math.pi / 5)) for i in range(10)]
    for y in range(13):
        for x in range(13):
            inside = False
            for i in range(10):
                (xa, ya), (xb, yb) = pts[i], pts[(i + 1) % 10]
                if (ya > y + 0.5) != (yb > y + 0.5) and x + 0.5 < xa + (y + 0.5 - ya) * (xb - xa) / (yb - ya): inside = not inside
            if inside: st.set(x, y, (206, 166, 56) if x < 7 else (152, 116, 36))
    st.set(5, 3, (240, 216, 124)); st.outline(K)
    rota = st.copy()
    for y in range(7, 14):
        for x in range(7, 14): rota.set(x, y, None)
    rota.outline(K); save('estrella', [st, rota])


def candileja():
    c = C(11, 8); shade_box(c, 0, 3, 11, 8, (48, 46, 48), (78, 76, 78), (30, 28, 30))
    c.rect(2, 0, 9, 3, (226, 196, 120)); c.rect(2, 0, 5, 1, (252, 238, 194)); c.set(5, 6, (120, 110, 90)); c.outline(K); save('candileja', [c])

def tickets():
    t = C(24, 10); pts = [(0, 6), (5, 5), (10, 6), (15, 3), (19, 3), (23, 1)]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        t.line(x0, y0, x1, y1, (226, 150, 60)); t.line(x0, y0 + 1, x1, y1 + 1, (210, 130, 46)); t.line(x0, y0 + 2, x1, y1 + 2, (156, 88, 30))
    t.outline(K); save('tickets', [t])


def marcador():
    m = C(34, 27); shade_box(m, 0, 0, 34, 27, (28, 24, 38), (90, 70, 112), (50, 42, 64))
    text(m, 17 - text_w('HI-SCORE') // 2, 2, 'HI-SCORE', (222, 92, 172))
    for k, (ini, pts) in enumerate((('ALF', '9870'), ('ROB', '7710'), ('???', '0000'))):
        text(m, 2, 8 + k * 6, ini, (110, 220, 230) if k < 2 else (156, 40, 40)); text(m, 17, 8 + k * 6, pts, (222, 212, 120))
    m.outline(K); save('marcador', [m])


# ---------------------------------------------------------------- MANTENIMIENTO (óxido, ladrillo)
def plano():
    p = C(40, 29); shade_box(p, 0, 0, 40, 29, (38, 66, 112), (58, 90, 138), (24, 42, 76))
    for x in range(5, 40, 7): p.rect(x, 1, x + 1, 28, (46, 76, 124))
    Wc = (196, 210, 226)
    p.pat(3, 3, ['.XXX.', 'X.X.X', '.XXX.', '..X..', '.XXX.', 'X.X.X', '..X..', '.X.X.', '.X.X.', 'XX.XX'], {'X': Wc})
    for k in range(4): p.rect(12, 4 + k * 3, 12 + (22 if k % 2 == 0 else 15), 5 + k * 3, Wc)
    text(p, 12, 20, 'ENDO-01', (168, 194, 224)); p.rect(36, 1, 39, 6, (196, 180, 120))   # cinta adhesiva
    p.outline(K); save('plano', [p])


def panel_herramientas():
    b = C(48, 30); shade_box(b, 0, 0, 48, 30, (118, 88, 56), (146, 112, 72), (78, 56, 34))
    for y in range(4, 29, 4):
        for x in range(4, 47, 4): b.set(x, y, (86, 62, 38))
    M, Mh, R = (146, 148, 152), (190, 192, 196), (164, 48, 38)
    b.pat(3, 3, ['.XX.', 'X..X', '.XX.', '.X..', '.X..', '.X..', '.X..', '.X..'], {'X': M})
    b.pat(9, 3, ['XXXXX', 'XXXXX', '..X..', '..Y..', '..Y..', '..Y..', '..Y..'], {'X': M, 'Y': R})
    b.pat(16, 3, ['X', 'X', 'X', 'Y', 'Y', 'Y', 'Y'], {'X': Mh, 'Y': (196, 162, 50)})
    b.pat(19, 3, ['X.X', 'XXX', '.X.', 'Y.Y', 'Y.Y', 'Y.Y'], {'X': M, 'Y': R})
    shade_box(b, 25, 3, 46, 12, (62, 64, 70), (88, 90, 96), (40, 40, 46)); text(b, 27, 5, 'CABLE', (204, 198, 178))
    for k in range(4):
        shade_box(b, 3 + k * 10, 16, 11 + k * 10, 26, (72, 74, 80), (98, 100, 106), (44, 44, 50))
    b.pat(5, 19, ['XX', 'X.', 'XX'], {'X': (194, 152, 60)}); b.pat(15, 20, ['XXX', 'X.X'], {'X': Mh})
    b.pat(26, 19, ['.X.', 'XXX', '.X.'], {'X': (184, 82, 40)}); b.pat(35, 20, ['X.X', '.X.'], {'X': Mh})
    b.outline(K); save('panel_herramientas', [b])


def foco_enjaulado():
    f = C(10, 12); f.rect(4, 0, 6, 2, (44, 44, 46)); f.rect(2, 2, 8, 3, (70, 68, 62))
    for y in range(3, 12):
        for x in range(0, 10):
            if x in (0, 9) or y in (3, 11) or (x in (3, 6) and y % 2 == 1): f.set(x, y, (72, 70, 62))
    f.rect(2, 5, 8, 10, (232, 204, 120)); f.rect(2, 5, 4, 7, (252, 240, 200)); f.outline(K); save('foco_enjaulado', [f])

def caja_merch():
    c = C(32, 18); shade_box(c, 0, 0, 32, 18, (134, 100, 62), (160, 124, 80), (96, 70, 42))
    c.rect(0, 0, 32, 3, (158, 122, 78)); c.rect(15, 0, 17, 3, (180, 152, 100))
    shade_box(c, 4, 6, 28, 14, (204, 196, 170), (220, 214, 190), (164, 156, 132)); text(c, 16 - text_w('MERCH') // 2, 7, 'MERCH', (124, 30, 30))
    c.outline(K); save('caja_merch', [c])


def cartel_texto(name, t, bg, ink):
    w = text_w(t) + 6; s = C(w, 9); shade_box(s, 0, 0, w, 9, bg, tuple(min(255, v + 20) for v in bg), tuple(int(v * 0.7) for v in bg))
    text(s, 3, 2, t, ink); s.outline(K); save(name, [s])


def comandas():
    r = C(42, 12); r.rect(0, 0, 42, 2, (152, 154, 158)); r.rect(0, 1, 42, 2, (92, 94, 100))
    for k, x in enumerate(range(1, 41, 7)):
        h = 7 + (k * 2) % 3; shade_box(r, x, 2, x + 6, 2 + h, (206, 200, 182), (222, 216, 198), (170, 164, 146))
        for ly in range(4, 1 + h, 2): r.rect(x + 1, ly, x + 4, ly + 1, (72, 68, 64))
        if k == 3: r.set(x + 4, 1 + h, (160, 40, 40))
    r.outline(K); save('comandas', [r])


# ---------------------------------------------------------------- CUARTO SECRETO / SALA CLAUSURADA (verdoso, enfermizo)
def tablon_pistas():
    t = C(48, 32); shade_box(t, 0, 0, 48, 32, (132, 96, 58), (156, 116, 72), (88, 62, 36))
    for y in range(3, 31, 3):
        for x in range(3 + (y % 2) * 2, 46, 5): t.set(x, y, (116, 84, 50))
    pins = []
    for (x, y, w, h, kind) in ((3, 3, 11, 9, 'foto'), (17, 2, 13, 10, 'diario'), (33, 3, 12, 9, 'foto2'), (4, 17, 12, 11, 'doc'), (20, 16, 11, 12, 'diario'), (34, 18, 11, 10, 'foto')):
        if kind.startswith('foto'):
            shade_box(t, x, y, x + w, y + h, (206, 196, 170), (222, 214, 190), (168, 160, 136)); t.rect(x + 1, y + 1, x + w - 1, y + h - 3, (64, 58, 50))
            t.pat(x + 3, y + 2, ['.X.X.', 'XXXXX', 'X.X.X', '.XXX.'], {'X': (26, 24, 22)})
            if kind == 'foto2': t.line(x + 1, y + 1, x + w - 2, y + h - 3, (176, 28, 28)); t.line(x + w - 2, y + 1, x + 1, y + h - 3, (176, 28, 28))
        else:
            shade_box(t, x, y, x + w, y + h, (194, 188, 166), (210, 204, 182), (156, 150, 130))
            if kind == 'diario': t.rect(x + 1, y + 1, x + w - 1, y + 3, (40, 38, 40))
            for ly in range(y + 4, y + h - 1, 2): t.rect(x + 2, ly, x + w - 3, ly + 1, (92, 88, 80))
        pins.append((x + w // 2, y)); t.set(x + w // 2, y, (196, 30, 30))
    for a, b in ((0, 1), (1, 2), (0, 3), (3, 4), (4, 5), (2, 5)): t.line(pins[a][0], pins[a][1], pins[b][0], pins[b][1], (170, 26, 26))
    t.outline(K); save('tablon_pistas', [t])


def banner_roto():
    w = 62; b = C(w, 14)
    for x in range(w):
        top = 1 + int(2 * (1 - ((x - w / 2) / (w / 2)) ** 2)); b.rect(x, top, x + 1, top + 10, (150, 118, 148) if (x // 5) % 2 else (174, 142, 168))
        b.set(x, top, (196, 168, 190))
    text(b, 3, 4, 'HAPPY BIRTHDAY', (64, 30, 62))
    for x in range(34, 44):
        for y in range(7 + (x % 3), 14): b.set(x, y, None)
    b.outline(K); peor = b.copy()
    for x in range(10, 30):
        for y in range(8 + (x % 4), 14): peor.set(x, y, None)
    peor.outline(K); save('banner_roto', [b, peor])


if __name__ == '__main__':
    for f in (foto_grupal, notas, indicador_rojo, aplique, guirnalda, globos, dibujos, cable_escenario, setlist, estrella, candileja,
              tickets, marcador, plano, panel_herramientas, foco_enjaulado, caja_merch, comandas, tablon_pistas, banner_roto):
        f()
    peluche('sp_freddy_caminar_frente', 'peluche_alfredo', 24)     # ~1/3 del ancho de la litera
    peluche('sp_bonnie_caminar_frente', 'peluche_bongo', 26)       # mismo alto que los peluches pintados del estante
    cartel_texto('cartel_personal', 'PRIVADO', (150, 140, 110), (122, 30, 26))
    cartel_texto('cartel_inventario', 'INVENTARIO', (196, 190, 170), (40, 40, 52))
    print('v2 generado')
