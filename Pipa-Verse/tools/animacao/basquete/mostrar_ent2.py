ORDEM_BQ = [("bq_enterrada_1mao", "ENTERRADA 1 MÃO"), ("bq_enterrada_2maos", "ENTERRADA 2 MÃOS")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\mostrar_todas_bq.py", encoding="utf-8").read())
from mathutils import Vector
for o in ("Tabela", "Aro"):
    if bpy.data.objects.get(o): bpy.data.objects[o].hide_set(True)
G = bpy.data.objects["Genies"]; P = G.pose.bones; ab = bpy.data.objects["AroBaixo"]; ab.hide_set(False); ab.hide_viewport = False
_AROS = {"bq_enterrada_1mao": Vector((3.842, 47.749, 1.64)), "bq_enterrada_2maos": Vector((3.941, 47.742, 1.64))}
import bmesh
av = bpy.data.objects.get("AroBaixo_ver")
if av is None:                                                           # anel sólido laranja (só para ver o aro na tela)
    me = bpy.data.meshes.new("AroBaixo_ver"); bm = bmesh.new()
    import math
    R, r, n, m = 1.0, 0.06, 48, 10
    vs = [[bm.verts.new(((R + r * math.cos(2 * math.pi * j / m)) * math.cos(2 * math.pi * i / n), (R + r * math.cos(2 * math.pi * j / m)) * math.sin(2 * math.pi * i / n), r * math.sin(2 * math.pi * j / m))) for j in range(m)] for i in range(n)]
    for i in range(n):
        for j in range(m): bm.faces.new((vs[i][j], vs[(i + 1) % n][j], vs[(i + 1) % n][(j + 1) % m], vs[i][(j + 1) % m]))
    bm.to_mesh(me); bm.free(); av = bpy.data.objects.new("AroBaixo_ver", me); bpy.context.scene.collection.objects.link(av)
    mt = bpy.data.materials.new("AroBaixo_laranja"); mt.diffuse_color = (1.0, 0.3, 0.02, 1.0); me.materials.append(mt)
av.scale = ab.scale; av.location = ab.location; av.color = (1.0, 0.3, 0.02, 1.0)
def _aro_da_acao(sc, *a):
    ac = G.animation_data.action
    if ac and ac.name in _AROS: ab.location = _AROS[ac.name]; av.location = _AROS[ac.name]
bpy.app.handlers.frame_change_post[:] = [h for h in bpy.app.handlers.frame_change_post if getattr(h, "__name__", "") != "_aro_da_acao"]
bpy.app.handlers.frame_change_post.append(_aro_da_acao)
hips = G.matrix_world @ P['Hips'].head; fim = ab.location.copy()
meio = (hips + fim) / 2; fwd = fim - hips; fwd.z = 0; fwd.normalize(); lado = fwd.cross(Vector((0, 0, 1))).normalized()
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; rv = area.spaces.active.region_3d
rv.view_rotation = (lado + Vector((0, 0, 0.18))).normalized().to_track_quat('Z', 'Y'); rv.view_location = meio + Vector((0, 0, 0.1)); rv.view_distance = 4.6
tx = bpy.data.objects.get("_Nome_Anim")
if tx: tx.location = meio + Vector((0, 0, 1.3)); tx.rotation_euler = rv.view_rotation.to_euler()
print("enterradas tocando com o aro baixo")
