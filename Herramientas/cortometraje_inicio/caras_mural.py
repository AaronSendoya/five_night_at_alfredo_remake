"""Recorta las cabezas de la foto del mural de la Sala de entrada (fondo aprobado: Herramientas/sala_entrada/fondo_v1.png)
para usarlas en el letrero del corto de inicio y en la foto grupal de la oficina (mismo estilo en todos los cuadros).

Uso: python caras_mural.py  ->  raw/cara_{bongo,alfredo,matilda,rufus}.png (RGBA, 1 px = 1 px del dibujo original)
Método: el contorno oscuro de cada personaje hace de muro; se rellena el telón desde los bordes y lo que queda
dentro del contorno es la cabeza (solo el trozo conectado al centro de su caja, cortado a la altura del cuello).
"""
from collections import deque
from pathlib import Path
import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
SRC = HERE.parents[0] / "sala_entrada/fondo_v1.png"
CROP = (1310, 266, 1642, 362)          # foto del mural (fondo 2x)
# Cajas (px 1x dentro del recorte), punto central y saturación máxima del telón (Alfredo es marrón apagado: más estricto).
HEADS = {
    "alfredo": ((3, 6, 38, 41), (20, 25), 12),
    "matilda": ((45, 12, 73, 41), (58, 28), 26),
    "bongo": ((81, 2, 113, 40), (97, 28), 26),
    "rufus": ((124, 12, 164, 43), (142, 30), 26),
}


def dil(m, n):
    for _ in range(n):
        m = m | np.roll(m, 1, 0) | np.roll(m, -1, 0) | np.roll(m, 1, 1) | np.roll(m, -1, 1)
    return m


def main():
    im = Image.open(SRC).convert("RGB").crop(CROP)
    im = im.resize((im.width // 2, im.height // 2), Image.NEAREST)
    a = np.asarray(im).astype(int)
    H, W = a.shape[:2]
    lum = a @ np.array([0.299, 0.587, 0.114])
    dark = lum < 55
    wall = dil(dark, 1)
    bg = np.zeros((H, W), bool)
    q = deque([(y, x) for y in range(H) for x in (0, W - 1)] + [(0, x) for x in range(W)])
    while q:
        y, x = q.popleft()
        if y < 0 or x < 0 or y >= H or x >= W or bg[y, x] or wall[y, x]: continue
        bg[y, x] = True
        q.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
    bg |= dil(bg, 1) & ~dark
    fg = ~bg
    out = HERE / "raw"
    for name, ((x0, y0, x1, y1), (cx, cy), satmax) in HEADS.items():
        box = np.zeros((H, W), bool); box[y0:y1, x0:x1] = True
        # Telón encerrado entre el contorno y la caja: se rellena también desde los lados y el borde de arriba.
        local = bg.copy()
        q = deque([(y0, x) for x in range(x0, x1)] + [(y, x0) for y in range(y0, y1)] + [(y, x1 - 1) for y in range(y0, y1)])
        while q:
            y, x = q.popleft()
            if y < y0 or x < x0 or y >= y1 or x >= x1 or local[y, x] or wall[y, x]: continue
            local[y, x] = True
            q.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
        local |= dil(local, 1) & ~dark
        m = ~local & box
        keep = np.zeros((H, W), bool); q = deque([(cy, cx)])
        while q:
            y, x = q.popleft()
            if y < 0 or x < 0 or y >= H or x >= W or keep[y, x] or not m[y, x]: continue
            keep[y, x] = True
            q.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
        # Restos del telón (gris cálido apagado) pegados por fuera del contorno: se quitan desde el borde hacia dentro.
        sat = a.max(2) - a.min(2)
        curtain = (sat < satmax) & (lum > 40) & (lum < 100) & (a[..., 0] >= a[..., 2])
        q = deque((y, x) for y in range(H) for x in range(W) if keep[y, x] and curtain[y, x] and
                  any(not (0 <= y + dy < H and 0 <= x + dx < W) or not keep[y + dy, x + dx] for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1))))
        while q:
            y, x = q.popleft()
            if not (0 <= y < H and 0 <= x < W) or not keep[y, x] or not curtain[y, x]: continue
            keep[y, x] = False
            q.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
        # Píxeles sueltos (menos de 2 vecinos opacos) fuera, varias pasadas.
        for _ in range(3):
            n = sum(np.roll(keep, s_, ax) for s_ in (1, -1) for ax in (0, 1))
            keep &= n >= 2
        rgba = np.dstack([a, keep * 255]).astype(np.uint8)
        head = Image.fromarray(rgba, "RGBA")
        head = head.crop(head.getbbox())
        if name == "alfredo":   # franja del telón pegada a la izquierda (mismo tono que su pelaje)
            px = np.asarray(head).copy(); px[:, :3, 3] = 0; px[:9, :5, 3] = 0; px[:3, :, 3] = 0; px[29:, :6, 3] = 0
            head = Image.fromarray(px, "RGBA"); head = head.crop(head.getbbox())
        head.save(out / f"cara_{name}.png")
        print(name, head.size)


if __name__ == "__main__":
    main()
