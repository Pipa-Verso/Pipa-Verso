# Mede o bmx_bunnyhop_APROVADA com os mesmos conferidores do bmx_manobras (biomecânica, colisões, corpo×bike, tremor).
import bpy, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]; sc = bpy.context.scene; CORPO = bpy.data.objects["Default"]
def upd(): bpy.context.view_layer.update()
def PH(b): return G.matrix_world @ G.pose.bones[b].head
P = PH; W = G.matrix_world
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd(); bio = Biomecanica(G)
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\colisao.py", encoding="utf-8").read())
def _slot(ad, a):
    ad.action = a
    if a is not None and hasattr(ad, "action_slot") and a.slots: ad.action_slot = a.slots[0]
_slot(G.animation_data, bpy.data.actions["bmx_bunnyhop_APROVADA"]); BR.animation_data_create(); _slot(BR.animation_data, bpy.data.actions["bmx_bunnyhop_bike_APROVADA"])
PEC = [o for o in BR.children if o.type == 'MESH' and not o.name.startswith(("Grip", "Pedal"))]
POL = [tuple(p.vertices) for p in CORPO.data.polygons]; fora = {}; bike = {}; colm = 0
for f in range(0, 42):
    sc.frame_set(f); upd()
    for k, v, lim in bio.fora(bio.medir()): fora.setdefault(k, []).append((f, v))
    c = colisoes(); colm = max(colm, max(x[0] for x in c.values()))
    vs = _malha(); arv = BVHTree.FromPolygons(vs, POL)
    for o in PEC:
        n = len(arv.overlap(_bvh_obj(o)))
        if n: bike.setdefault(o.name, []).append(f)
print("BUNNY APROVADO — bio fora:", {k: (min(x[1] for x in q), max(x[1] for x in q), q[0][0], q[-1][0]) for k, q in fora.items()})
print("membro×corpo máx mm:", round(colm * 1000, 1), "| corpo×bike:", {k: (v[0], v[-1], len(v)) for k, v in bike.items()})
