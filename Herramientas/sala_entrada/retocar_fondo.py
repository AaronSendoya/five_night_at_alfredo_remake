"""Retoques del fondo de la Sala de entrada (sp_fondo_entrada, 2752x1536).

Uso: python retocar_fondo.py
Parte siempre de fondo_v1.png (el fondo aprobado del boceto, copia en esta carpeta) y escribe el del juego:
  - quita las dos bancas de abajo (piso rellenado fila a fila desde 68 px más arriba, el paso de las baldosas)
  - pone en su lugar una mesa de fiesta abandonada y un juego infantil de monedas (raw/, Pixel Engine),
    oscurecidos y enfriados para la penumbra de la sala, con sombra de contacto
  - abre un hueco oscuro bajo el mostrador (el escondite): sin puertas de gabinete, fondo en sombra
"""
from pathlib import Path
import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / "Assets/_Game/Art/Backgrounds/sp_fondo_entrada/sp_fondo_entrada_0.png"


def fill_floor(a, x0, y0, x1, y1, dy=68):
    for y in range(y0, y1):
        a[y, x0:x1] = a[y - dy, x0:x1]


def place(a, sprite, x, y, scale=2, k=0.5, cool=(0.92, 0.96, 1.12)):
    s = sprite.resize((sprite.width * scale, sprite.height * scale), Image.NEAREST)
    p = np.asarray(s).astype(float)
    rgb = p[..., :3] * k * np.array(cool)
    alpha = p[..., 3:4] / 255.0
    h, w = p.shape[:2]
    # Sombra de contacto: elipse oscura bajo la base.
    yy, xx = np.mgrid[0:h, 0:w]
    cy, cx = h * 0.9, w * 0.5
    sh = np.clip(1 - (((xx - cx) / (w * 0.48)) ** 2 + ((yy - cy) / (h * 0.12)) ** 2), 0, 1)[..., None] * 0.55
    reg = a[y:y + h, x:x + w].astype(float)
    reg = reg * (1 - sh)
    reg = reg * (1 - alpha) + rgb * alpha
    a[y:y + h, x:x + w] = reg.clip(0, 255).astype(np.uint8)


def cavity(a, x0, y0, x1, y1):
    """Hueco bajo el mostrador: casi negro arriba (sombra de la tapa), un poco del fondo abajo."""
    h = y1 - y0
    for i, y in enumerate(range(y0, y1)):
        t = i / h
        base = np.array([10, 9, 13]) * (1 - t) + np.array([24, 22, 30]) * t
        a[y, x0:x1] = base
    a[y0:y0 + 6, x0:x1] = (6, 5, 8)                 # canto de la tapa
    a[y0:y1, x0:x0 + 5] = (34, 28, 30)              # lateral izquierdo del mueble
    a[y0:y1, x1 - 5:x1] = (34, 28, 30)              # lateral derecho
    # Tablero del fondo apenas visible (dos vetas horizontales).
    for yy in (y0 + h // 2, y0 + h // 2 + 22):
        a[yy:yy + 2, x0 + 8:x1 - 8] = (30, 27, 34)
    # Una caja de cartón vieja y aplastada al fondo, a la izquierda.
    a[y1 - 30:y1 - 6, x0 + 14:x0 + 62] = (28, 24, 22)
    a[y1 - 30:y1 - 26, x0 + 14:x0 + 62] = (36, 31, 28)


def main():
    a = np.asarray(Image.open(HERE / "fondo_v1.png").convert("RGB")).copy()
    fill_floor(a, 1436, 1214, 1832, 1412)
    fill_floor(a, 1976, 1214, 2372, 1412)
    place(a, Image.open(HERE / "raw/mesa_fiesta.png").convert("RGBA"), 1508, 1212)
    place(a, Image.open(HERE / "raw/juego_cohete.png").convert("RGBA"), 2080, 1208)
    cavity(a, 462, 1092, 728, 1188)
    Image.fromarray(a).save(OUT)
    print("escrito", OUT)


if __name__ == "__main__":
    main()
