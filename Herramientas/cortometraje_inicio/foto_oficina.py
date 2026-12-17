"""Foto grupal de la oficina (sp_deco_foto_grupal, 160x40, 2 cuadros) con las caras del mural de la Sala de entrada.

Uso: python foto_oficina.py
Parte de raw/foto_grupal_original_{0,1}.png (copia de la foto anterior). Rehace el fondo de rayas en los cuatro
lugares y pega Alfredo, Matilda, Bongo, Rufus (raw/cara_*.png, de caras_mural.py) y Fausto en sepia con la paleta de
la foto. Fausto no sale en el mural: su cara se saca del sprite del juego (sp_springbonnie) con el mismo tratamiento
(textura suave, sepia y contorno). En el cuadro 1 se le vuelven a poner encima los rayones de la foto original.
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / "Assets/_Game/Art/Props/sp_deco_foto_grupal"
X0, X1, Y0, Y1 = 6, 154, 6, 31            # zona de las cinco caras (la foto va de x 6 a 153, y 6 a 30)
SCRATCH = (131, 9, 152, 25)                # rayones sobre Fausto en el cuadro 1 de la foto original
STRIPE = [(72, 60, 48), (72, 60, 48), (60, 60, 36), (60, 60, 36), (60, 60, 36), (60, 60, 36)]
SEPIA = [(36, 24, 0), (48, 36, 24), (72, 60, 48), (84, 72, 60), (108, 96, 84), (120, 108, 96),
         (132, 120, 96), (180, 168, 156), (216, 204, 192)]


def sepia(head):
    a = np.asarray(head).astype(float)
    lum = a[..., :3] @ np.array([0.299, 0.587, 0.114])
    lum = (lum - lum[a[..., 3] > 0].min()) / max(1.0, np.ptp(lum[a[..., 3] > 0])) * 255   # todo el rango del sepia
    lum = 255 * (lum / 255) ** 0.75                    # un poco más claro: en 24 px el detalle se pierde en sombra
    lum = 255 / (1 + np.exp(-(lum - 128) / 34))        # más contraste (curva en S)
    ramp = np.array([sum(c) / 3 for c in SEPIA])
    ramp = (ramp - ramp.min()) / (ramp.max() - ramp.min()) * 255
    idx = np.abs(lum[..., None] - ramp[None, None, :]).argmin(-1)
    out = np.zeros(a.shape, np.uint8)
    out[..., :3] = np.array(SEPIA)[idx]
    out[..., 3] = np.where(a[..., 3] > 0, 255, 0)
    # Contorno oscuro de 1 px alrededor de la silueta (como las otras fotos del juego).
    m = out[..., 3] > 0
    pad = np.pad(m, 1)
    ring = (pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]) & ~m
    edge = m & ~(pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:])
    out[edge] = (36, 24, 0, 255)
    return Image.fromarray(out, "RGBA")


def fausto_head():
    """Cabeza de Fausto desde su sprite (filas 0-24), ampliada y suavizada para parecerse a las del mural."""
    src = Image.open(HERE.parents[1] / "Assets/_Game/Art/Characters/sp_springbonnie_caminar_frente/sp_springbonnie_caminar_frente_0.png").convert("RGBA")
    head = src.crop((0, 0, src.width, 25))
    head = head.crop(head.getbbox())
    big = head.resize((head.width * 3, head.height * 3), Image.NEAREST).filter(ImageFilter.GaussianBlur(1.2))
    a = np.asarray(big).copy()
    a[..., 3] = np.where(a[..., 3] > 110, 255, 0)
    return Image.fromarray(a, "RGBA")


def main():
    names = ("alfredo", "matilda", "bongo", "rufus", "fausto")
    slot_w = (X1 - X0) / 5
    for f in (0, 1):
        base = np.asarray(Image.open(HERE / f"raw/foto_grupal_original_{f}.png").convert("RGBA")).copy()
        for x in range(X0, X1):
            base[Y0:Y1, x, :3] = STRIPE[(x - X0) % 6]
        img = Image.fromarray(base, "RGBA")
        for i, n in enumerate(names):
            h = fausto_head() if n == "fausto" else Image.open(HERE / f"raw/cara_{n}.png").convert("RGBA")
            k = min(25 / h.height, (slot_w - 1) / h.width)
            h = h.resize((max(1, round(h.width * k)), max(1, round(h.height * k))), Image.LANCZOS)
            h = sepia(h)
            x = round(X0 + slot_w * i + (slot_w - h.width) / 2)
            img.alpha_composite(h, (x, Y1 - h.height))
        if f == 1:      # los rayones de la foto original, encima de la cara nueva de Fausto
            o0 = np.asarray(Image.open(HERE / "raw/foto_grupal_original_0.png").convert("RGBA")).astype(int)
            o1 = np.asarray(Image.open(HERE / "raw/foto_grupal_original_1.png").convert("RGBA"))
            px = np.asarray(img).copy()
            x0, y0, x1, y1 = SCRATCH
            for y in range(y0, y1):
                for x in range(x0, x1):
                    c = o1[y, x].astype(int)
                    if (c != o0[y, x]).any() and c[:3].sum() > 330: px[y, x] = o1[y, x]   # solo los trazos claros
            img = Image.fromarray(px, "RGBA")
        img.save(OUT / f"sp_deco_foto_grupal_{f}.png")
    print("ok")


if __name__ == "__main__":
    main()
