"""
Recupera las versiones v1 de los decorados (las que mejor funcionaban: foto, carteles e imágenes de pared con
su detalle original) y conserva las luminarias redibujadas (aplique, foco enjaulado, indicador, candileja) y el
peluche de Bongo. Añade el soporte de los tubos fluorescentes de la Despensa.
Uso (desde la raíz del proyecto): python ArtePiloto/Decoracion/restaurar_v1.py
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import generar_sprites_deco_v1 as v1
import generar_sprites_deco as v3

# ---- v1: foto con un efecto de pixel art sutil (sin motas aleatorias; tonos sepia agrupados de 12 en 12)
_wear = v1.C.wear
v1.C.wear = lambda *a, **k: None
v1.foto_grupal()
v1.C.wear = _wear
for i in (0, 1):
    p = os.path.join(v1.PROPS, 'sp_deco_foto_grupal', f'sp_deco_foto_grupal_{i}.png')
    px = v1.read_rgba(p)
    px = [[(c[0] // 12 * 12, c[1] // 12 * 12, c[2] // 12 * 12, c[3]) if c[3] else None for c in r] for r in px]
    v1.write_rgba(p, px)

for f in (v1.notas, v1.guirnalda, v1.globos, v1.dibujos, v1.cable_escenario, v1.setlist, v1.estrella, v1.tickets,
          v1.marcador, v1.caja_merch, v1.comandas, v1.banner_roto):   # plano, panel y tablón retirados
    f()
v1.cartel_texto('cartel_personal', 'SOLO PERSONAL', (150, 140, 110), (120, 30, 26))
v1.cartel_texto('cartel_inventario', 'INVENTARIO', (196, 190, 170), (40, 40, 50))

# ---- luminarias (versión con carcasa/soporte visibles) y peluche de Bongo: se conservan las actuales
for f in (v3.aplique, v3.foco_enjaulado, v3.indicador_rojo, v3.candileja):
    f()
v3.peluche('sp_bonnie_caminar_frente', 'peluche_bongo', 26)


# ---- Despensa: soporte del tubo fluorescente pintado en el fondo (cables al techo + carcasa), escala k = 2
def luminaria_tubo():
    W, H = 196, 306
    c = v3.C(W, H)
    metal, metal_hi, metal_lo, cable = (84, 90, 94), (122, 130, 134), (50, 54, 58), (34, 34, 38)
    # carcasa: labio superior, tapas laterales y labio inferior; el tubo del fondo queda visible en medio
    c.rect(0, H - 13, W, H - 11, metal); c.rect(0, H - 13, W, H - 12, metal_hi)
    c.rect(0, H - 11, 4, H, metal_lo); c.rect(W - 4, H - 11, W, H, metal_lo)
    c.rect(0, H - 11, 1, H, metal); c.rect(0, H - 1, W, H, metal_lo)
    for x in (40, 98, 156): c.set(x, H - 12, metal_lo)                                 # tornillos
    c.outline(v3.K)                                                                     # contorno solo en la carcasa
    for x in (22, W - 23):                                                              # cables (dentro de la carcasa, lejos de los postes)
        c.rect(x - 4, 0, x + 5, 3, metal_lo); c.rect(x - 3, 0, x + 4, 1, metal)         # florón en el techo
        for y in range(3, H - 15):                                                      # cadena de 2 px: núcleo oscuro + filo metálico
            c.set(x, y, cable); c.set(x + 1, y, (104, 110, 114) if y % 4 else (60, 62, 66))
            if y % 4 == 0: c.set(x - 1, y, cable)
        c.rect(x - 1, H - 16, x + 2, H - 13, metal_lo)                                  # gancho
    v3.save('luminaria_tubo', [c])


luminaria_tubo()
print('restaurado v1 + luminarias')
