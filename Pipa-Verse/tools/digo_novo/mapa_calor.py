# Mapa de calor da distorção: em cada vértice, o maior estiramento/encolhimento das arestas em TODOS os quadros da ação.
import bpy, numpy as np, math
from mathutils import Vector, Euler
ACAO = globals().get("ACAO", "andar"); PREF = globals().get("PREF", "16")
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
me = C.data; nv = len(me.vertices)
ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
def coords():
    ev = C.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh()
    a = np.empty(len(m.vertices) * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
N.animation_data.action = None
for pb in N.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update(); c0 = coords(); L0 = np.linalg.norm(c0[ed[:, 0]] - c0[ed[:, 1]], axis=1); ok = L0 > 1e-5
a = bpy.data.actions[ACAO]; N.animation_data.action = a
if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
f0, f1 = int(a.frame_range[0]), int(a.frame_range[1])
mx = np.zeros(nv); pior_q = np.zeros(nv, int)
for f in range(f0, f1 + 1):
    bpy.context.scene.frame_set(f); c = coords()
    d = np.zeros(len(ed)); d[ok] = np.abs(np.log(np.linalg.norm(c[ed[ok, 0]] - c[ed[ok, 1]], axis=1) / L0[ok]))
    v = np.zeros(nv); np.maximum.at(v, ed[:, 0], d); np.maximum.at(v, ed[:, 1], d)
    m = v > mx; mx[m] = v[m]; pior_q[m] = f
pct = 100 * (np.exp(mx) - 1)
# regiões por altura/lado para o relatório
co = c0; z = co[:, 2]
for nome, m in (("cabeça", z > 1.25), ("tronco/ombros", (z > 0.85) & (z <= 1.25) & (np.abs(co[:, 0]) < 0.25)), ("braços", (np.abs(co[:, 0]) >= 0.25)),
                ("short", (z > 0.42) & (z <= 0.85) & (np.abs(co[:, 0]) < 0.25)), ("pernas", (z > 0.14) & (z <= 0.42)), ("tênis", z <= 0.14)):
    p = pct[m]; print(f"{nome:14s} 95%: {np.percentile(p,95):6.0f}%  99%: {np.percentile(p,99):6.0f}%  máx {p.max():6.0f}%  vértices >30%: {(p>30).sum()}")
# cor: verde ≤10 %, amarelo 30 %, vermelho ≥60 %
t = np.clip(pct / 60.0, 0, 1)
cor = np.stack([np.clip(2 * t, 0, 1), np.clip(2 - 2 * t, 0, 1), np.zeros(nv), np.ones(nv)], 1).astype(np.float32)
at = me.color_attributes.get("distorcao") or me.color_attributes.new("distorcao", 'FLOAT_COLOR', 'POINT')
at.data.foreach_set("color", cor.ravel())
me.color_attributes.active_color = at
# fotos no quadro de repouso? não: no quadro do maior problema geral, de 4 lados
qp = int(np.bincount(pior_q[pct > 30]).argmax()) if (pct > 30).any() else f0
bpy.context.scene.frame_set(qp)
w, ar = next((w, a_) for w in bpy.context.window_manager.windows for a_ in w.screen.areas if a_.type == 'VIEW_3D'); sp = ar.spaces.active; r3 = sp.region_3d
sp.shading.type = 'SOLID'; sp.shading.color_type = 'VERTEX'; sp.shading.light = 'FLAT'; sp.overlay.show_overlays = False
reg = [g for g in ar.regions if g.type == 'WINDOW'][0]; sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = 700, 900
h = N.matrix_world @ N.pose.bones["Hips"].head
for nome, yaw in (("frente", -35), ("lado", 90), ("costas", 180), ("lado2", 270)):
    r3.view_location = Vector((h.x, h.y, 0.8)); r3.view_distance = 2.0; r3.view_perspective = 'PERSP'
    r3.view_rotation = Euler((math.radians(75), 0, math.radians(yaw)), 'XYZ').to_quaternion()
    with bpy.context.temp_override(window=w, area=ar, region=reg): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(rf"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/fotos/{PREF}_{ACAO}_{nome}.png")
sp.shading.type = 'MATERIAL'; sp.shading.light = 'STUDIO'
print("quadro mostrado", qp)
