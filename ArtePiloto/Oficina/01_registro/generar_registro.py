"""
Plantilla de registro de la Oficina en píxeles lógicos (704 x 407).
Lee (solo lectura) Assets/_Game/Data/map.json y usa las constantes de los builders.
Ejecutar desde ArtePiloto/Oficina:  python 01_registro/generar_registro.py
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
sys.path.insert(0, os.path.join(ROOT, '03_master'))
from pxio import read_png, write_png

PROJ = os.path.abspath(os.path.join(ROOT, '..', '..'))
MAP = os.path.join(PROJ, 'Assets', '_Game', 'Data', 'map.json')
ZX, ZY, K = -129.0, -119.0, 4.348          # zona Oficina y px GM por texel nuevo
IMG_X, IMG_Y = 1 / 4.0, 407 / 1536.0       # px img actual -> texel nuevo


def gm(x, y):
    return ((x - ZX) / K, (y - ZY) / K)


def rect_gm(x, y, w, h):
    a = gm(x, y); b = gm(x + w, y + h)
    return [round(a[0], 1), round(a[1], 1), round(b[0], 1), round(b[1], 1)]


def img_pt(px, py):
    return [round(px * IMG_X, 1), round(py * IMG_Y, 1)]


def build():
    m = json.load(open(MAP, encoding='utf-8'))
    z = next(q for q in m['zones'] if q['name'] == 'Oficina')
    x1, y1 = z['x'] + z['w'], z['y'] + z['h']
    reg = {'lienzo': [704, 407], 'texel_gm': K, 'zona': [z['x'], z['y'], z['w'], z['h']],
           'colisiones': [], 'pasos': [], 'puertas': [], 'placas': [], 'luces': [], 'pantallas': {}, 'independientes': {}}
    for it in m['instances']:
        if not (z['x'] <= it['x'] <= x1 and z['y'] <= it['y'] <= y1):
            continue
        o = it['obj']
        if o in ('obj_pared', 'obj_pared_2'):
            reg['colisiones'].append({'tipo': 'pared' if o == 'obj_pared' else 'obstaculo', 'capa': it['layer'],
                                      'rect': rect_gm(it['x'], it['y'], it['sx'] * 32, it['sy'] * 32)})
        elif o == 'obj_warp':
            reg['pasos'].append(rect_gm(it['x'], it['y'], it['sx'] * 32, it['sy'] * 32))
        elif o == 'obj_escondite':
            c = gm(it['x'] + 16, it['y'] + 16)
            reg['independientes']['escondite'] = {'centro': [round(c[0], 1), round(c[1], 1)], 'radio': round(3.4 * 32 / K, 1)}
        elif o == 'obj_pc_trigger':
            c = gm(it['x'], it['y']); reg['independientes']['monitor_camaras_trigger'] = [round(c[0], 1), round(c[1], 1)]
        elif o == 'obj_jugador':
            c = gm(it['x'], it['y']); reg['independientes']['jugador_inicio'] = [round(c[0], 1), round(c[1], 1)]
    # Puertas: GameSceneBuilder.BuildOfficeDoor (ShutterTopGm 144,7 · ShutterHeightGm 380 · PlateCenterGm 324)
    for name, cx, plate in (('arcade', 941.7, 1151.5), ('comedor', 2470.5, 2680.0)):
        reg['puertas'].append({'nombre': name, 'hueco_cortina': rect_gm(cx - 120, 144.7, 240, 380), 'umbral_y': round(gm(0, 524.7)[1], 1)})
        c = gm(plate, 324.0)
        reg['placas'].append({'puerta': name, 'rect': [round(c[0] - 7.4, 1), round(c[1] - 12.5, 1), round(c[0] + 7.4, 1), round(c[1] + 12.5, 1)]})
    # Luces: RoomLightsBuilder (px img)
    for n, px, py in (('Pantalla 1', 1545, 498), ('Pantalla 2', 1688, 371), ('Pantalla 3', 1690, 494), ('Pantalla 4', 1820, 412),
                      ('Pantalla 5', 1821, 516), ('Pantalla 6', 1932, 536), ('Lampara de escritorio', 1881, 600), ('LED de pared', 1177, 352)):
        reg['luces'].append({'nombre': n, 'pos': img_pt(px, py)})
    # Pantallas: componentes opacos de sp_pantallas_apagadas (OfficeDeskBuilder: 1486,336 · 488x258 px img)
    reg['pantallas'] = {'mon1': [373, 121, 400, 143], 'mon2': [412, 91, 432, 106], 'mon3': [409, 120, 436, 142],
                        'mon4': [445, 102, 466, 117], 'mon5': [445, 129, 465, 145],
                        'mon6_paralelogramo': [[475, 128], [491, 135], [491, 156], [475, 149]]}
    reg['independientes'].update({
        'capa_pantallas_apagadas': [371.5, 89.0, 493.5, 157.4],
        'ventilador_escritorio': [339.0, 124.0, 361.0, 155.8],
        'telefono_contenido': [338.0, 156.0, 364.4, 179.6],
        'linterna_contenido': [457.5, 306.1, 471.3, 323.1],
    })
    return reg


def draw(reg, base=None, scale=1):
    W, H = 704, 407
    if base is None:
        img = [[(24, 24, 28)] * W for _ in range(H)]
    else:
        img = [[tuple(int(v * 0.55) for v in c) for c in row] for row in base]
    img = [[c for c in row for _ in range(scale)] for row in img for _ in range(scale)]

    def put(x, y, c):
        x, y = int(round(x * scale)), int(round(y * scale))
        if 0 <= x < W * scale and 0 <= y < H * scale:
            img[y][x] = c

    def box(r, c):
        x0, y0, x1, y1 = [v * scale for v in r]
        for x in range(int(x0), int(x1) + 1):
            for y in (y0, y1):
                if 0 <= int(y) < H * scale and 0 <= x < W * scale: img[int(y)][x] = c
        for y in range(int(y0), int(y1) + 1):
            for x in (x0, x1):
                if 0 <= y < H * scale and 0 <= int(x) < W * scale: img[y][int(x)] = c

    def cross(p, c, s=3):
        for d in range(-s * scale, s * scale + 1):
            put(p[0] + d / scale, p[1], c); put(p[0], p[1] + d / scale, c)

    for c in reg['colisiones']:
        box(c['rect'], (230, 60, 60) if c['tipo'] == 'pared' else (255, 150, 40))
    for r in reg['pasos']:
        box(r, (255, 255, 255))
    for d in reg['puertas']:
        box(d['hueco_cortina'], (250, 230, 60))
        for x in range(int(d['hueco_cortina'][0] * scale), int(d['hueco_cortina'][2] * scale)):
            put(x / scale, d['umbral_y'], (250, 230, 60))
    for p in reg['placas']:
        box(p['rect'], (255, 120, 200))
    for k, r in reg['pantallas'].items():
        if k.startswith('mon6'):
            pts = r
            for i in range(4):
                (xa, ya), (xb, yb) = pts[i], pts[(i + 1) % 4]
                n = int(max(abs(xb - xa), abs(yb - ya)) * scale) + 1
                for t in range(n + 1):
                    put(xa + (xb - xa) * t / n, ya + (yb - ya) * t / n, (80, 160, 255))
        else:
            box(r, (80, 160, 255))
    for l in reg['luces']:
        cross(l['pos'], (60, 240, 255))
    ind = reg['independientes']
    for k in ('capa_pantallas_apagadas', 'ventilador_escritorio', 'telefono_contenido', 'linterna_contenido'):
        box(ind[k], (230, 80, 255))
    e = ind['escondite']
    import math
    for a in range(0, 360, 2):
        put(e['centro'][0] + e['radio'] * math.cos(math.radians(a)), e['centro'][1] + e['radio'] * math.sin(math.radians(a)), (80, 255, 120))
    cross(ind['monitor_camaras_trigger'], (255, 255, 255), 2)
    cross(ind['jugador_inicio'], (80, 255, 120), 2)
    return img


if __name__ == '__main__':
    reg = build()
    json.dump(reg, open(os.path.join(HERE, 'registro_oficina.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    write_png(os.path.join(HERE, 'registro_oficina_704x407.png'), draw(reg))
    write_png(os.path.join(HERE, 'registro_oficina_x2.png'), draw(reg, scale=2))
    art = os.path.join(ROOT, '04_export', 'sp_fondo_oficina_px_v01.png')
    if os.path.exists(art):
        _, _, px = read_png(art)
        write_png(os.path.join(ROOT, '05_comparativas', 'superposicion_registro_v01_x2.png'), draw(reg, px, scale=2))
    print('colisiones', len(reg['colisiones']), 'pasos', len(reg['pasos']))
