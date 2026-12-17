"""Agrega la Sala de entrada a Data/map.json (zona, paredes, obstáculos, pasos y escondite) y abre la puerta
lateral izquierda del Escenario. Se puede ejecutar más de una vez: primero quita lo que haya agregado antes.
Coordenadas de diseño en píxeles del fondo sp_fondo_entrada (2752x1536, origen arriba a la izquierda)."""
import json, sys

p = sys.argv[1]
m = json.load(open(p, encoding="utf-8"))
ZX, ZY, SX, SY = -64.0, 8416.0, 2944.0 / 2752.0, 1.0
LAYER = "Instancia_Entrada"
m["zones"] = [z for z in m["zones"] if z["name"] != "Entrada"]
m["instances"] = [i for i in m["instances"] if i["layer"] not in (LAYER, "Entrada_puerta_escenario")]
m["zones"].append({"name": "Entrada", "sprite": "sp_fondo_entrada", "x": ZX, "y": ZY, "w": 2752 * SX, "h": 1536.0, "sx": SX, "sy": SY})

def inst(obj, x, y, sx, sy, layer=LAYER, target=None, arrival="sp_shadow_caminar_frente"):
    d = {"obj": obj, "layer": layer, "x": round(x, 3), "y": round(y, 3), "sx": round(sx, 5), "sy": round(sy, 5), "rot": 0.0,
         "hasTarget": target is not None, "tx": target[0] if target else 0.0, "ty": target[1] if target else 0.0, "arrival": arrival}
    m["instances"].append(d)

def box(obj, ix0, iy0, ix1, iy1):
    """Bloque de colisión dado en píxeles del fondo de la Entrada."""
    inst(obj, ZX + ix0 * SX, ZY + iy0 * SY, (ix1 - ix0) * SX / 32.0, (iy1 - iy0) * SY / 32.0)

# ---- Paredes ----
box("obj_pared", 0, 0, 2752, 650)          # muro del fondo (incluye la puerta de vidrio WELCOME, cerrada)
box("obj_pared", 0, 650, 112, 1536)        # muro izquierdo
box("obj_pared", 2640, 650, 2752, 1185)    # muro derecho, sobre la puerta lateral
box("obj_pared", 2640, 1345, 2752, 1536)   # muro derecho, bajo la puerta lateral
box("obj_pared", 2700, 1185, 2752, 1345)   # tope detrás de la puerta lateral
box("obj_pared", 112, 1412, 2640, 1536)    # muro inferior
# ---- Muebles (huella en el piso) ----
# Sólidos recortados: cubren la base de cada mueble, no todo el dibujo; así el guardia se acerca hasta el borde y,
# visto desde abajo, la parte alta del mueble queda "detrás" de él (sensación de profundidad).
box("obj_pared_2", 112, 1030, 860, 1172)   # mostrador: tramo largo con la caja registradora
box("obj_pared_2", 878, 1030, 1030, 1270)  # mostrador: tramo vertical (abajo queda el hueco para entrar a la caja)
box("obj_pared_2", 1290, 650, 1632, 708)   # banca del fondo
box("obj_pared_2", 1730, 650, 1788, 716)   # máquina de chicles
box("obj_pared_2", 1530, 1322, 1740, 1400) # mesa de fiesta abandonada (donde estaba la banca izquierda)
box("obj_pared_2", 2110, 1318, 2240, 1398) # juego infantil de monedas (donde estaba la banca derecha)
# ---- Escondite: el hueco abierto bajo el mostrador ----
hx, hy = ZX + 595 * SX, ZY + 1205 * SY
inst("obj_escondite", hx - 16, hy - 16, 1.0, 1.0)

# ---- Puerta lateral: Entrada (derecha) <-> Escenario (izquierda) ----
ESC = next(z for z in m["zones"] if z["name"] == "Escenario")
def esc(ix, iy): return (ESC["x"] + ix * ESC["sx"], ESC["y"] + iy * ESC["sy"])
dest_esc = esc(135, 1190)                       # piso delante de la puerta nueva del Escenario
dest_ent = (ZX + 2530 * SX, ZY + 1268 * SY)     # piso delante de la puerta lateral de la Entrada
inst("obj_warp", ZX + 2600 * SX, ZY + 1192 * SY, 40 * SX / 32.0, 148 / 32.0, target=dest_esc, arrival="sp_shadow_caminar_derecha")
inst("obj_warp", 0.0, 4384.0, 1.0, 5.75, layer="Entrada_puerta_escenario", target=dest_ent, arrival="sp_shadow_caminar_izquierda")
inst("obj_pared", -64.0, 4378.0, 2.0, 6.0, layer="Entrada_puerta_escenario")   # tope detrás del paso

# Muro izquierdo del Escenario: se abre el hueco de la puerta (y 4378-4570).
gone = 0
keep = []
for i in m["instances"]:
    if i["obj"] == "obj_pared" and i["layer"] == "Instancia_Escenario_Principal" and i["x"] == 0.0 and i["sx"] == 1.0:
        top, bot = i["y"], i["y"] + i["sy"] * 32
        if top >= 4378 and bot <= 4506:
            gone += 1; continue
        if top == 4506.0:   # tramo largo 4506-4762: empieza ahora en 4570
            i["y"] = 4570.0; i["sy"] = (4762.0 - 4570.0) / 32.0
    keep.append(i)
m["instances"] = keep
print("bloques de muro quitados del Escenario:", gone)
open(p, "w", encoding="utf-8", newline="").write(json.dumps(m))
print("zonas", len(m["zones"]), "instancias", len(m["instances"]))
