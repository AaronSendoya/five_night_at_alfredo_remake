"""Compone las capas del corto de inicio (noche 1) a partir de las imágenes generadas en raw/.

Uso: python componer.py
Escribe en Assets/_Game/Art/{Backgrounds,Props}/sp_corto_*/sp_corto_*_N.png (pivote centrado: sin entrada en sprites.json).

  sp_corto_exterior   fachada 2x con el letrero apagado (tubos oscuros y caras a oscuras)
  sp_corto_letrero    N cuadros: "ALFREDO'S PIZZERÍA" encendido hasta la letra k (recorte del letrero)
  sp_corto_caras      4 cuadros: la cara k encendida (mismo recorte del letrero)
  sp_corto_ventana    silueta de Alfredo tras la ventana derecha (solo se ve con el relámpago)
  sp_corto_cielo      carretera 2x completa (fondo fijo)
  sp_corto_casas      franja media (casas, postes) con borde superior difuminado
  sp_corto_calle      franja de la calle
  sp_corto_poste      poste en silueta para el primer plano
  sp_corto_auto       el auto del guardia (vista lateral, mira a la derecha)
Imprime las posiciones (px de la imagen 2x) que usa IntroCinematic.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
RAW = Path(__file__).resolve().parent / "raw"
ART = ROOT / "Assets/_Game/Art"
CHAR = ART / "Characters"
FONT = ROOT / "Assets/_Game/Resources/Fonts/Handjet-Bold.ttf"


def save(img, group, name, i=0):
    d = ART / group / name
    d.mkdir(parents=True, exist_ok=True)
    img.save(d / f"{name}_{i}.png")


def up2(img):
    return img.resize((img.width * 2, img.height * 2), Image.NEAREST)


def head(sprite, rows):
    im = Image.open(CHAR / f"{sprite}_caminar_frente/{sprite}_caminar_frente_0.png").convert("RGBA")
    h = im.crop((0, 0, im.width, rows))
    return h.crop(h.getbbox())


def quant_glow(mask, radius, color, strength):
    """Halo en 3 escalones (pixel art, sin degradado suave)."""
    g = np.asarray(mask.filter(ImageFilter.GaussianBlur(radius)), dtype=np.float32) / 255.0
    a = np.where(g > 0.30, 0.55, np.where(g > 0.14, 0.33, np.where(g > 0.05, 0.16, 0.0))) * strength
    out = np.zeros((mask.height, mask.width, 4), np.uint8)
    out[..., 0], out[..., 1], out[..., 2] = color
    out[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def exterior():
    base = up2(Image.open(RAW / "exterior.png").convert("RGBA"))
    # Recorte del letrero (2x) y panel interior.
    CROP = (1180, 116, 2360, 476)
    PX0, PY0, PX1, PY1 = 1240, 172, 2304, 414
    cw, ch = CROP[2] - CROP[0], CROP[3] - CROP[1]

    # --- Caras: Bongo, Alfredo, Matilda, Rufus (del mural de la Sala de entrada), x3,5 ---
    # Caras recortadas de la foto del mural de la Sala de entrada (caras_mural.py): mismo estilo que los cuadros.
    heads = [Image.open(RAW / f"cara_{n}.png").convert("RGBA") for n in ("bongo", "alfredo", "matilda", "rufus")]
    heads = [h.resize((round(h.width * 3.5), round(h.height * 3.5)), Image.NEAREST) for h in heads]
    gap = 46
    total = sum(h.width for h in heads) + gap * 3
    x = (PX0 + PX1) // 2 - total // 2
    row_bottom = 306
    head_pos = []
    for h in heads:
        head_pos.append((x, row_bottom - h.height))
        x += h.width + gap

    # --- Texto en neón: se dibuja a 1x sin suavizado y se dobla (bordes de píxel) ---
    text = "ALFREDO'S PIZZERÍA"
    font = ImageFont.truetype(str(FONT), 58)
    tw = font.getlength(text)
    tx0 = ((PX0 + PX1) / 2) / 2 - tw / 2
    top = font.getbbox("AZ")[1]          # margen superior de la fuente: la mayúscula empieza justo bajo las caras
    ty0 = 320 / 2 - top
    glyphs = []
    cursor = tx0
    for c in text:
        if c != " ":
            m = Image.new("L", (base.width // 2, base.height // 2), 0)
            d = ImageDraw.Draw(m); d.fontmode = "1"
            d.text((cursor, ty0), c, font=font, fill=255)
            glyphs.append(up2(m))
        cursor += font.getlength(c)

    # Base: tubos apagados y caras a oscuras.
    arr = np.asarray(base).copy()
    allm = np.zeros(arr.shape[:2], bool)
    for g in glyphs: allm |= np.asarray(g) > 0
    arr[allm] = (64, 46, 60, 255)
    base = Image.fromarray(arr, "RGBA")
    for h, p in zip(heads, head_pos):
        a = np.asarray(h).astype(np.float32)
        dark = a.copy(); dark[..., :3] = a[..., :3] * 0.22 + np.array([10, 10, 16]) * 0.5
        base.alpha_composite(Image.fromarray(dark.clip(0, 255).astype(np.uint8), "RGBA"), p)
    save(base.convert("RGB"), "Backgrounds", "sp_corto_exterior")

    # Letras encendidas, una tras otra.
    for k in range(len(glyphs)):
        m = Image.new("L", base.size, 0)
        for g in glyphs[:k + 1]: m = Image.fromarray(np.maximum(np.asarray(m), np.asarray(g)))
        mc = m.crop(CROP)
        layer = quant_glow(mc, 9, (255, 70, 160), 1.0)
        tube = np.zeros((ch, cw, 4), np.uint8)
        mm = np.asarray(mc) > 0
        tube[mm] = (255, 120, 196, 255)
        # Núcleo claro: píxeles interiores del trazo.
        er = np.asarray(mc.filter(ImageFilter.MinFilter(3))) > 0
        tube[er] = (255, 222, 240, 255)
        layer.alpha_composite(Image.fromarray(tube, "RGBA"))
        save(layer, "Props", "sp_corto_letrero", k)

    # Caras encendidas (una por cuadro), con halo cálido.
    for i, (h, p) in enumerate(zip(heads, head_pos)):
        layer = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        mask = Image.new("L", (cw, ch), 0)
        mask.paste(h.getchannel("A"), (p[0] - CROP[0], p[1] - CROP[1]))
        layer.alpha_composite(quant_glow(mask, 12, (255, 214, 150), 0.8))
        lit = np.asarray(h).astype(np.float32)
        lit[..., :3] = lit[..., :3] * 1.12 + 6
        layer.alpha_composite(Image.fromarray(lit.clip(0, 255).astype(np.uint8), "RGBA"), (p[0] - CROP[0], p[1] - CROP[1]))
        save(layer, "Props", "sp_corto_caras", i)

    # Silueta tras la ventana derecha: solo sobre el vidrio oscuro (las persianas quedan delante).
    WIN = (2250, 660, 2752, 940)
    win = np.asarray(base.crop(WIN).convert("RGB")).astype(np.float32)
    lum = win @ np.array([0.299, 0.587, 0.114])
    fr = Image.open(CHAR / "sp_freddy_caminar_frente/sp_freddy_caminar_frente_0.png").convert("RGBA")
    fra = np.asarray(fr)
    eyes = (fra[..., 2] > 150) & (fra[..., 0] < 140) & (fra[..., 3] > 0)   # ojos azules del sprite
    S = 5
    sil = np.zeros((WIN[3] - WIN[1], WIN[2] - WIN[0], 4), np.uint8)
    ox, oy = 170, 70
    for y in range(fra.shape[0]):
        for x in range(fra.shape[1]):
            if fra[y, x, 3] == 0: continue
            col = (210, 235, 255, 255) if eyes[y, x] else (14, 14, 20, 255)
            sil[oy + y * S: oy + (y + 1) * S, ox + x * S: ox + (x + 1) * S] = col
    sil[lum > 70] = 0
    save(Image.fromarray(sil, "RGBA"), "Props", "sp_corto_ventana")

    door = (1760, 1130)     # tapete WELCOME (2x)
    print("exterior", base.size, "letrero", CROP, "ventana", WIN, "puerta", door, "letras", len(glyphs))


def drive():
    img = up2(Image.open(RAW / "carretera.png").convert("RGBA"))
    W, H = img.size
    save(img.convert("RGB"), "Backgrounds", "sp_corto_cielo")
    MID0, MID1 = 320, 1000
    mid = img.crop((0, MID0, W, MID1))
    a = np.asarray(mid).copy()
    feather = 90
    for y in range(feather):
        a[y, :, 3] = int(255 * (y / feather))
    save(Image.fromarray(a, "RGBA"), "Backgrounds", "sp_corto_casas")
    save(img.crop((0, MID1, W, H)), "Backgrounds", "sp_corto_calle")
    print("carretera", img.size, "casas", (MID0, MID1), "calle", (MID1, H))

    # Poste en silueta (1x) para pasar por delante muy rápido.
    p = Image.new("RGBA", (44, 330), (0, 0, 0, 0))
    d = ImageDraw.Draw(p)
    c = (8, 9, 13, 255)
    d.rectangle((19, 10, 25, 329), fill=c)
    d.rectangle((4, 22, 40, 26), fill=c)
    d.rectangle((8, 40, 36, 43), fill=c)
    for x in (5, 15, 29, 39):
        d.rectangle((x - 1, 16, x + 1, 21), fill=c)
    d.rectangle((26, 60, 30, 72), fill=c)   # transformador
    save(up2(p), "Props", "sp_corto_poste")

    car = Image.open(RAW / "auto.png").convert("RGBA")
    save(car, "Props", "sp_corto_auto")
    print("auto", car.size)


if __name__ == "__main__":
    exterior()
    drive()
