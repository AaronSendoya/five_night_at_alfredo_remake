"""Piezas del estallido de la puerta tapiada (corto de la noche 4).

Uso: python piezas.py
  sp_puerta_tapiada_secreto  recorte de la puerta cerrada del fondo (mismo rectángulo que sp_puerta_abierta_secreto);
                             tiembla con cada golpe antes del estallido. Pivote arriba a la izquierda (sprites.json).
  sp_tabla_puerta            0-1: las dos tablas de la X (300x24, horizontales; el corto las gira a su ángulo)
                             2-7: tablones de la hoja de la puerta, con puntas astilladas
                             8-11: astillas pequeñas
Paleta tomada del propio fondo para que no parezcan pegadas.
"""
import json
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/_Game/Art"
DOOR = (1316, 72, 1540, 356)
rng = np.random.default_rng(4)


def save(img, group, name, i=0):
    d = ART / group / name
    d.mkdir(parents=True, exist_ok=True)
    img.save(d / f"{name}_{i}.png")


def plank(length, width, base, dark, jag_left, jag_right, nails):
    a = np.zeros((width, length, 4), np.uint8)
    for y in range(width):
        for x in range(length):
            n = rng.normal(0, 4) + 5 * np.sin(x * 0.21 + y * 1.7) * (y % 5 == 2)   # vetas
            c = np.array(base, float) + n
            if y < 2 or y >= width - 3: c = np.array(dark, float) + n * 0.5        # canto en sombra
            a[y, x, :3] = c.clip(0, 255); a[y, x, 3] = 255
    # Puntas astilladas: dientes irregulares.
    for side, jag in ((0, jag_left), (1, jag_right)):
        if not jag: continue
        for y in range(width):
            cut = int(abs(rng.normal(0, 5))) + (y * 7 % 5)
            if side == 0: a[y, :cut, 3] = 0
            else: a[y, length - cut:, 3] = 0
    for nx in nails:
        a[width // 2 - 1:width // 2 + 2, nx - 1:nx + 2, :3] = (120, 118, 112)
        a[width // 2, nx, :3] = (170, 168, 160)
    return Image.fromarray(a, "RGBA")


def main():
    bg = Image.open(ART / "Backgrounds/sp_fondo_cuarto_secreto/sp_fondo_cuarto_secreto_0.png").convert("RGBA")
    save(bg.crop(DOOR), "Backgrounds", "sp_puerta_tapiada_secreto")
    # Colores del propio dibujo: tabla de la X y hoja de la puerta.
    arr = np.asarray(bg.convert("RGB")).astype(int)
    x_col = arr[200, 1420]; door_col = arr[320, 1350]
    print("color tabla", x_col, "color hoja", door_col)
    pieces = [plank(300, 24, x_col, x_col * 0.45, False, False, (12, 286)),
              plank(300, 24, x_col, x_col * 0.45, False, False, (12, 286))]
    for L, W in ((110, 26), (96, 24), (84, 26), (70, 22), (120, 24), (64, 20)):
        pieces.append(plank(L, W, door_col * 2.1 + 6, door_col * 1.0, True, rng.random() < 0.7, ()))
    for L, W in ((22, 5), (16, 4), (28, 6), (12, 4)):
        pieces.append(plank(L, W, x_col * 1.1, x_col * 0.5, True, True, ()))
    for i, p in enumerate(pieces):
        save(p, "Props", "sp_tabla_puerta", i)

    meta = ROOT / "Assets/_Game/Data/sprites.json"
    d = json.loads(meta.read_text(encoding="utf-8"))
    if not any(s["name"] == "sp_puerta_tapiada_secreto" for s in d["sprites"]):
        d["sprites"].append({"name": "sp_puerta_tapiada_secreto", "w": DOOR[2] - DOOR[0], "h": DOOR[3] - DOOR[1],
                             "ox": 0, "oy": 0, "frames": 1, "fps": 30.0, "group": "Backgrounds"})
        meta.write_text(json.dumps(d), encoding="utf-8")
    print(len(pieces), "piezas")


if __name__ == "__main__":
    main()
