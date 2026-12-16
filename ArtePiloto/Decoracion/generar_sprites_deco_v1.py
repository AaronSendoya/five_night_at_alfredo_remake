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


# ================================================================= OFICINA
def foto_grupal():
    names = ['sp_freddy_caminar_frente', 'sp_chica_caminar_frente', 'sp_bonnie_caminar_frente', 'sp_foxy_caminar_frente', 'sp_springbonnie_caminar_frente']
    W, H = 5 * 30 + 10, 40
    base = C(W, H)
    base.rect(0, 0, W, H, (92, 72, 46)); base.box(0, 0, W, H, (54, 40, 26)); base.box(1, 1, W - 1, H - 1, (120, 96, 62))
    base.rect(4, 4, W - 4, H - 4, (196, 176, 136))          # papel fotográfico (borde blanco envejecido)
    base.rect(6, 6, W - 6, H - 9, (70, 60, 46))              # fondo de la foto (telón)
    for x in range(6, W - 6, 6): base.rect(x, 6, x + 2, H - 9, (82, 70, 52))
    crops = []
    for k, n in enumerate(names):
        fr = char_frame(n)
        # busto: 28 columnas centrales, filas superiores con contenido
        rows = [r for r in fr if any(c[3] > 0 for c in r)]
        x0 = 10; bust = [r[x0:x0 + 28] for r in rows[:H - 15]]
        crops.append(bust)
        ox, oy = 8 + k * 30, 7
        for j, r in enumerate(bust):
            for i, c in enumerate(r):
                if c[3] > 128 and oy + j < H - 9: base.set(ox + i, oy + j, sepia(c))
    base.wear(3, 60, (150, 132, 100), (214, 196, 160), only=None)
    text(base, 8, H - 8, 'ALFREDO', (110, 90, 64)); text(base, W - 8 - text_w('1987'), H - 8, '1987', (110, 90, 64))
    base.set(W // 2, 0, (40, 40, 44)); base.set(W // 2 - 1, 0, (40, 40, 44))   # clavo
    rayada = base.copy()                                     # noche 5+: el rostro de Fausto rayado
    r = random.Random(9)
    for _ in range(26):
        x = 8 + 4 * 30 + r.randrange(6, 22); y = 9 + r.randrange(0, 14)
        rayada.line(x, y, x + r.choice((-3, 3)), y + 3, (226, 214, 190))
    save('foto_grupal', [base, rayada])


def notas():
    frames = []
    for k, (paper, ink) in enumerate((((200, 176, 70), (60, 52, 40)), ((196, 192, 176), (40, 46, 70)), ((196, 120, 130), (70, 30, 34)))):
        n = C(12, 12)
        n.rect(0, 0, 12, 12, paper)
        n.rect(0, 10, 12, 12, tuple(int(v * 0.8) for v in paper))
        for ly in (3, 5, 7): n.rect(2, ly, 2 + (9 if ly != 7 else 5), ly + 1, ink)
        if k == 0: n.set(10, 2, (160, 40, 36)); n.set(10, 3, (160, 40, 36))
        n.set(5, 0, (140, 40, 40)); n.set(6, 0, (140, 40, 40))   # chincheta
        n.wear(k, 6, tuple(int(v * 0.85) for v in paper))
        n.outline(); frames.append(n)
    alarma = frames[2].copy()                                 # noche 5+: tachada en rojo
    alarma.line(1, 2, 11, 9, (150, 20, 20)); alarma.line(1, 9, 11, 2, (150, 20, 20))
    save('nota', frames + [alarma])


def lampara_indicador():
    on = C(8, 6)
    on.rect(0, 3, 8, 6, (54, 56, 60)); on.rect(1, 3, 7, 4, (84, 88, 92))
    on.rect(2, 0, 6, 3, (176, 40, 34)); on.set(3, 0, (236, 110, 90)); on.set(2, 1, (236, 110, 90))
    on.outline(); save('indicador_rojo', [on])


# ================================================================= COMEDOR
def guirnalda():
    W = 120; g = C(W, 14); cols = [(160, 52, 50), (64, 104, 150), (186, 152, 60), (88, 132, 80), (150, 76, 140)]
    for x in range(W):
        y = int(1 + 3 * (1 - ((x - W / 2) / (W / 2)) ** 2)); g.set(x, y, (40, 36, 34))
    for k, x in enumerate(range(3, W - 6, 10)):
        y = int(1 + 3 * (1 - ((x + 3 - W / 2) / (W / 2)) ** 2)) + 1
        c = cols[k % 5]; d = tuple(int(v * 0.72) for v in c)
        for j in range(7):
            for i in range(j // 2, 7 - j // 2): g.set(x + i, y + j, c if i < 4 else d)
        if k % 3 == 1: g.set(x + 3, y + 1, (226, 210, 180))
    g.wear(4, 10, (60, 50, 46)); save('guirnalda', [g])


def globos():
    frames = []
    for k, (c, d) in enumerate((((168, 46, 44), (112, 28, 30)), ((60, 98, 156), (36, 60, 104)), ((170, 140, 50), (118, 94, 30)))):
        b = C(12, 30)
        for y in range(14):
            for x in range(12):
                if ((x - 5.5) / 5.5) ** 2 + ((y - 6.5) / 7) ** 2 <= 1: b.set(x, y, c if x < 7 else d)
        b.set(3, 3, (230, 220, 210)); b.set(3, 4, (230, 220, 210)); b.set(5, 14, d)
        for y in range(15, 30): b.set(6 + (1 if (y // 4) % 2 else 0), y, (170, 166, 150))
        b.outline(); frames.append(b)
    desinflado = C(12, 30)
    for y in range(20, 28):
        for x in range(2, 10):
            if ((x - 5.5) / 4) ** 2 + ((y - 24) / 3.5) ** 2 <= 1: desinflado.set(x, y, (120, 36, 36) if x < 7 else (86, 24, 26))
    for y in range(13, 20): desinflado.set(6, y, (150, 146, 132))
    desinflado.outline(); frames.append(desinflado)
    save('globo', frames)


def dibujos():
    def hoja():
        h = C(24, 18); h.rect(0, 0, 24, 18, (204, 198, 180)); h.rect(0, 16, 24, 18, (172, 166, 148)); return h
    a = hoja()                                               # Alfredo y un niño, con sol
    a.pat(3, 3, ['.X...X.', 'XXXXXXX', 'X.X.X.X', 'XXXXXXX', '.XXXXX.', '.X...X.'], {'X': (120, 76, 40)})
    a.pat(13, 6, ['.X.', 'XXX', '.X.', 'X.X'], {'X': (50, 80, 160)})
    a.pat(18, 1, ['.X.', 'XXX', '.X.'], {'X': (210, 170, 40)}); a.line(1, 13, 22, 13, (70, 140, 60))
    b = hoja()                                               # la banda (cuatro figuras)
    for k, col in enumerate(((120, 76, 40), (190, 160, 50), (90, 80, 170), (160, 60, 40))):
        b.pat(2 + k * 5, 4, ['X.X', 'XXX', 'XXX', '.X.', 'X.X'], {'X': col})
    b.line(1, 12, 22, 12, (160, 40, 40))
    c = hoja()                                               # versión oscura: garabato negro sobre el dibujo
    c.px = [r[:] for r in a.px]
    r = random.Random(5)
    for _ in range(16):
        x, y = r.randrange(2, 22), r.randrange(2, 14); c.line(x, y, x + r.randrange(-6, 6), y + r.randrange(-3, 3), (24, 22, 24))
    text(c, 4, 12, 'HELP', (150, 20, 20))
    for f in (a, b, c):
        f.wear(f is c, 10, (186, 180, 160)); f.set(11, 0, (150, 40, 40)); f.outline()
    save('dibujo', [a, b, c])


def aplique():
    s = C(8, 10)
    s.rect(3, 0, 5, 4, (60, 58, 56)); s.rect(1, 4, 7, 8, (170, 120, 60)); s.rect(2, 5, 6, 7, (234, 196, 120))
    s.rect(1, 8, 7, 9, (104, 72, 40)); s.set(3, 5, (250, 232, 180)); s.outline(); save('aplique', [s])


# ================================================================= ESCENARIO
def cable_escenario():
    c = C(70, 16)
    pts = [(0, 4), (10, 8), (22, 11), (34, 9), (46, 12), (58, 8), (69, 10)]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        c.line(x0, y0, x1, y1, (26, 26, 30)); c.line(x0, y0 + 1, x1, y1 + 1, (14, 14, 16))
    for x in (18, 19, 20, 21): c.set(x, 10, (190, 170, 60)); c.set(x, 12, (190, 170, 60))   # cinta adhesiva
    c.rect(18, 9, 22, 13, (196, 176, 70))
    save('cable_escenario', [c])


def setlist():
    s = C(12, 15); s.rect(0, 0, 12, 15, (200, 194, 176)); s.rect(0, 0, 12, 2, (196, 176, 70))
    for ly in (4, 6, 8, 10, 12): s.rect(2, ly, 2 + (8 if ly % 4 else 6), ly + 1, (50, 46, 60))
    s.set(10, 12, (150, 30, 30)); s.wear(2, 8, (176, 170, 150)); s.outline(); save('setlist', [s])


def estrella():
    st = C(17, 17); cx, cy = 8, 8
    import math
    pts = [(cx + (8 if i % 2 == 0 else 3.4) * math.sin(i * math.pi / 5), cy - (8 if i % 2 == 0 else 3.4) * math.cos(i * math.pi / 5)) for i in range(10)]
    for y in range(17):
        for x in range(17):
            inside = False
            for i in range(10):
                (xa, ya), (xb, yb) = pts[i], pts[(i + 1) % 10]
                if (ya > y) != (yb > y) and x < xa + (y - ya) * (xb - xa) / (yb - ya): inside = not inside
            if inside: st.set(x, y, (204, 164, 54) if x < 9 else (150, 116, 36))
    st.set(6, 5, (240, 214, 120)); st.set(7, 4, (240, 214, 120)); st.wear(6, 12, (120, 92, 30)); st.outline()
    rota = st.copy()                                          # noche 5+: arrancada a medias
    for y in range(10, 17):
        for x in range(9, 17): rota.set(x, y, None)
    rota.outline(); save('estrella', [st, rota])


def candileja():
    c = C(9, 6); c.rect(0, 2, 9, 6, (46, 44, 46)); c.rect(1, 2, 8, 3, (78, 76, 78))
    c.rect(2, 0, 7, 2, (226, 196, 120)); c.set(3, 0, (250, 236, 190)); c.outline(); save('candileja', [c])


# ================================================================= ARCADE
def tickets():
    t = C(24, 10)
    pts = [(0, 7), (5, 5), (10, 6), (15, 3), (19, 4), (23, 1)]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        for d in range(3): t.line(x0, y0 + d, x1, y1 + d, (196, 120, 44) if d < 2 else (150, 84, 28))
    for x in range(2, 23, 4): t.set(x, [p for p in pts if p[0] <= x][-1][1] + 1, (226, 200, 140))
    t.outline(); save('tickets', [t])


def marcador():
    m = C(40, 30); m.rect(0, 0, 40, 30, (26, 24, 34)); m.box(0, 0, 40, 30, (90, 70, 110)); m.box(1, 1, 39, 29, (52, 44, 66))
    text(m, 20 - text_w('HI-SCORE') // 2, 3, 'HI-SCORE', (220, 90, 170))
    for k, (ini, pts) in enumerate((('ALF', '9870'), ('ROB', '7710'), ('???', '0000'))):
        text(m, 4, 11 + k * 6, ini, (110, 220, 230) if k < 2 else (150, 40, 40)); text(m, 22, 11 + k * 6, pts, (220, 210, 120))
    m.wear(8, 14, (40, 36, 50)); m.outline(); save('marcador', [m])


# ================================================================= MANTENIMIENTO / ALMACÉN / CUARTO SECRETO
def plano():
    p = C(52, 38); p.rect(0, 0, 52, 38, (40, 70, 120)); p.box(0, 0, 52, 38, (26, 44, 80))
    for x in range(4, 52, 6): p.rect(x, 1, x + 1, 37, (48, 80, 132))
    for y in range(4, 38, 6): p.rect(1, y, 51, y + 1, (48, 80, 132))
    W_ = (200, 214, 230)
    p.pat(6, 4, ['..XXXX..', '.X....X.', 'X.XX.X.X', 'X......X', '.X.XX.X.', '..XXXX..', '...XX...', '..XXXX..', '.X.XX.X.',
                 'X..XX..X', 'X..XX..X', '...XX...', '..X..X..', '..X..X..', '..X..X..', '.XX..XX.'], {'X': W_})
    for k in range(5): p.rect(22, 6 + k * 4, 22 + (20 if k % 2 == 0 else 14), 7 + k * 4, W_)
    text(p, 22, 30, 'ENDO-01', (170, 196, 226)); p.set(2, 2, (170, 40, 40)); p.set(49, 2, (170, 40, 40))
    p.wear(11, 30, (32, 58, 100)); p.outline(); save('plano', [p])


def panel_herramientas():
    b = C(58, 40); b.rect(0, 0, 58, 40, (120, 92, 60)); b.box(0, 0, 58, 40, (72, 52, 32))
    for y in range(3, 40, 4):
        for x in range(3, 58, 4): b.set(x, y, (86, 64, 40))
    M, Md, R = (150, 152, 156), (96, 98, 104), (160, 50, 40)
    b.pat(5, 4, ['.XXX.', 'X...X', '.XXX.', '..X..', '..X..', '..X..', '..X..', '..X..', '..X..', '.XXX.'], {'X': M})   # llave
    b.pat(14, 4, ['XXXXXX', 'XXXXXX', '..XX..', '..XX..', '..YY..', '..YY..', '..YY..', '..YY..', '..YY..'], {'X': M, 'Y': R})  # martillo
    b.pat(24, 4, ['.X', '.X', '.X', '.X', 'XX', 'YY', 'YY', 'YY', 'YY'], {'X': M, 'Y': (190, 160, 50)})   # destornillador
    b.pat(30, 4, ['X...X', 'XX.XX', '.XXX.', '..X..', '.Y.Y.', 'Y...Y', 'Y...Y', 'Y...Y'], {'X': M, 'Y': R})   # alicates
    b.rect(36, 5, 57, 16, (60, 62, 66)); b.box(36, 5, 57, 16, Md); text(b, 38, 8, 'CABLE', (200, 196, 180))   # caja
    for k in range(4): b.rect(6 + k * 12, 22, 14 + k * 12, 34, (70, 72, 78)); b.box(6 + k * 12, 22, 14 + k * 12, 34, (40, 40, 44))
    b.pat(8, 25, ['XX.', 'X.X', 'XX.'], {'X': (190, 150, 60)}); b.pat(20, 26, ['XXX', 'X.X'], {'X': M})   # piezas clasificadas
    b.pat(32, 25, ['.X.', 'XXX', '.X.'], {'X': (180, 80, 40)}); b.pat(44, 26, ['X.X', '.X.'], {'X': M})
    text(b, 4, 35, 'NO TOCAR', (40, 30, 20)); b.wear(12, 40, (96, 70, 44)); b.outline(); save('panel_herramientas', [b])


def foco_enjaulado():
    f = C(10, 12); f.rect(4, 0, 6, 3, (40, 40, 42))
    for y in range(3, 11):
        for x in range(1, 9): f.set(x, y, (60, 58, 52) if (x + y) % 3 == 0 or x in (1, 8) or y in (3, 10) else None)
    f.rect(3, 5, 7, 9, (226, 200, 120)); f.set(4, 5, (250, 238, 200)); f.outline(); save('foco_enjaulado', [f])


def caja_merch():
    c = C(42, 24); c.rect(0, 0, 42, 24, (132, 100, 62)); c.rect(0, 0, 42, 5, (156, 122, 78)); c.rect(20, 0, 22, 5, (178, 150, 100))
    c.rect(0, 20, 42, 24, (100, 74, 44)); c.rect(3, 8, 39, 17, (200, 192, 168)); c.box(3, 8, 39, 17, (60, 50, 40))
    text(c, 21 - text_w('MERCH 87') // 2, 10, 'MERCH 87', (120, 30, 30)); c.wear(13, 24, (104, 78, 46)); c.outline(); save('caja_merch', [c])


def cartel_texto(name, t, bg, ink, w=None):
    w = w or text_w(t) + 8; s = C(w, 11); s.rect(0, 0, w, 11, bg); s.box(0, 0, w, 11, tuple(int(v * 0.6) for v in bg))
    text(s, (w - text_w(t)) // 2, 3, t, ink); s.wear(len(t), w // 3, tuple(int(v * 0.8) for v in bg)); s.outline(); save(name, [s])


def tablon_pistas():
    t = C(64, 42); t.rect(0, 0, 64, 42, (150, 108, 64)); t.box(0, 0, 64, 42, (82, 56, 30)); t.box(1, 1, 63, 41, (110, 78, 44))
    for y in range(3, 41, 3):
        for x in range((y % 2) * 2 + 3, 62, 5): t.set(x, y, (132, 94, 54))
    pins = []
    # recortes, fotos y documentos
    for (x, y, w, h, kind) in ((4, 4, 14, 11, 'foto'), (22, 3, 18, 13, 'diario'), (44, 5, 16, 12, 'foto2'), (6, 22, 16, 14, 'doc'), (28, 20, 14, 16, 'diario'), (46, 24, 14, 12, 'foto')):
        if kind.startswith('foto'):
            t.rect(x, y, x + w, y + h, (210, 200, 176)); t.rect(x + 1, y + 1, x + w - 1, y + h - 3, (70, 62, 52))
            t.pat(x + 3, y + 2, ['.X.X.', 'XXXXX', 'X.X.X', 'XXXXX', '.XXX.'], {'X': (30, 26, 24)})
            if kind == 'foto2': t.line(x + 1, y + 1, x + w - 2, y + h - 4, (176, 30, 30)); t.line(x + w - 2, y + 1, x + 1, y + h - 4, (176, 30, 30))
        else:
            t.rect(x, y, x + w, y + h, (196, 190, 168))
            if kind == 'diario': t.rect(x + 1, y + 1, x + w - 1, y + 3, (40, 38, 40))
            for ly in range(y + 5, y + h - 1, 2): t.rect(x + 2, ly, x + w - 2 - (ly % 3) * 2, ly + 1, (90, 86, 80))
        pins.append((x + w // 2, y)); t.set(x + w // 2, y, (190, 30, 30))
    for a, b in ((0, 1), (1, 2), (0, 3), (3, 4), (4, 5), (2, 5)):
        t.line(pins[a][0], pins[a][1], pins[b][0], pins[b][1], (176, 28, 28))
    t.wear(14, 40, (120, 86, 50)); t.outline(); save('tablon_pistas', [t])


def comandas():
    r = C(56, 16); r.rect(0, 0, 56, 3, (150, 152, 156)); r.rect(0, 2, 56, 3, (90, 92, 98))
    for k, x in enumerate(range(2, 54, 9)):
        h = 10 + (k * 3) % 4
        r.rect(x, 3, x + 7, 3 + h, (206, 200, 182)); r.rect(x, 3, x + 7, 4, (170, 166, 150))
        for ly in range(6, 3 + h - 1, 2): r.rect(x + 1, ly, x + 6 - (ly % 4 == 0) * 2, ly + 1, (70, 66, 64))
        if k == 3: r.set(x + 5, 3 + h - 2, (160, 40, 40))
    r.wear(15, 14, (180, 176, 160)); r.outline(); save('comandas', [r])


def banner_roto():
    w = 80; b = C(w, 18)
    for x in range(w):
        top = 2 + int(2 * (1 - ((x - w / 2) / (w / 2)) ** 2)); b.rect(x, top, x + 1, top + 12, (150, 120, 150) if (x // 6) % 2 else (176, 146, 170))
    text(b, 6, 6, 'HAPPY BIRTHDAY', (60, 30, 60))
    for x in range(44, 58):                                   # rasgado
        for y in range(9 + (x % 3), 18): b.set(x, y, None)
    b.wear(16, 60, (110, 90, 110), (60, 56, 50)); b.outline()
    peor = b.copy()                                           # noche 5+: más rasgado
    for x in range(14, 40):
        for y in range(10 + (x % 4), 18): peor.set(x, y, None)
    peor.outline(); save('banner_roto', [b, peor])


if __name__ == '__main__':
    for f in (foto_grupal, notas, lampara_indicador, guirnalda, globos, dibujos, aplique, cable_escenario, setlist, estrella,
              candileja, tickets, marcador, plano, panel_herramientas, foco_enjaulado, caja_merch, tablon_pistas, comandas, banner_roto):
        f()
    cartel_texto('cartel_personal', 'SOLO PERSONAL', (150, 140, 110), (120, 30, 26))
    cartel_texto('cartel_inventario', 'INVENTARIO', (196, 190, 170), (40, 40, 50))
    print('sprites decorativos generados en', PROPS)
