# Alivia a tela durante a geração (06/10): modo sólido e esconde na tela o salão do ônibus atrás do motorista.
import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == "VIEW_3D"][0]
ar.spaces.active.shading.type = 'SOLID'
esc = []
for o in bpy.data.collections["Mot_Onibus"].all_objects:
    if o.type != 'MESH' or o.name.startswith("Onibus_"): continue
    cs = [o.matrix_world @ Vector(c) - O for c in o.bound_box]
    ymin = min(c.y for c in cs)
    if ymin > -3.6 or o.name.startswith(("bancos", "balaustres", "catraca", "caixas_", "lanternas", "escotilha", "detalhe-", "lampadas", "porta2", "validador", "letreiro")):
        o.hide_set(True); esc.append(o.name)
print("escondidos na tela:", len(esc))
