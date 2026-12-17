# Pinta a malha (atributo de cor "Distorcao") com a pior deformação de cada vértice no quadro Q: branco = ok, vermelho = esticado/amassado.
import bpy
from mathutils import Vector as V
OBJ = globals().get("OBJ", "Quati"); ARMN = globals().get("ARMN", "Quati_rig"); ACAO = globals().get("ACAO", "qt_fucar"); Q = globals().get("Q", 46)
g = bpy.data.objects[OBJ]; arm = bpy.data.objects[ARMN]; arm.animation_data.action = bpy.data.actions[ACAO]; bpy.context.scene.frame_set(Q); bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = [0.0] * len(g.data.vertices)
for e in g.data.edges:
    a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
    if l0 < 1e-6: continue
    r = (me.vertices[a].co - me.vertices[b].co).length / l0; dv = max(0.0, (r - 1.0) / 0.5, (1.0 - r) / 0.4)
    pior[a] = max(pior[a], dv); pior[b] = max(pior[b], dv)
g.evaluated_get(dg).to_mesh_clear()
at = g.data.color_attributes.get("Distorcao") or g.data.color_attributes.new("Distorcao", 'FLOAT_COLOR', 'POINT')
for i, d in enumerate(pior): d = min(1.0, d); at.data[i].color = (1.0, 1.0 - d, 1.0 - d, 1.0)
g.data.color_attributes.active_color = at
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); sp = area.spaces[0]
sp.shading.type = 'SOLID'; sp.shading.color_type = 'VERTEX'; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != OBJ + "_jogo")
OVERLAYS = False; SHADING = 'SOLID'
import types
for v in globals().get("VISTAS", ("lado", "outro", "baixo", "rosto34")):
    COL = OBJ + "_jogo"; VISTA = v; NOME = f"mapa_{OBJ}_{v}_{Q:02d}"; OBJS = [OBJ]; FIXO = globals().get("FIXO_M", (V((-0.15, -0.34, 0.0)), V((0.15, 0.45, 0.36))))
    src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read().replace("sp.shading.color_type = 'TEXTURE' if sp.shading.type == 'SOLID' else sp.shading.color_type", "sp.shading.color_type = 'VERTEX'")
    exec(src)
sp.shading.color_type = 'TEXTURE'
print("vértices vermelhos (>0,5):", sum(1 for d in pior if d > 0.5))
