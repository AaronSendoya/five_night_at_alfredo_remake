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


