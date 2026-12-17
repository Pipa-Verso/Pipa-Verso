import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import foto_lib; importlib.reload(foto_lib)
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
RAIO = globals().get("RAIO", 0.0216); GR = globals().get("GR", 0.0135)
cur, u, npal, V, centro = pegada_contorno("Left", RAIO, GR)
print({k: tuple(round(x) for x in v) for k, v in cur.items()})
zera(); dobrar_dedos("Left", cur); bpy.context.view_layer.update()
cw = mw @ centro; uw = (mw.to_3x3() @ u).normalized()
print("pele − cilindro (mm):", {k: round(1000 * v, 1) for k, v in pele_no_cilindro("Left", cw, uw, RAIO).items()})
import bmesh
from mathutils import Matrix
o = bpy.data.objects.get("ref_eixo")
if o is not None: bpy.data.objects.remove(o)
me_ = bpy.data.meshes.new("ref_eixo"); o = bpy.data.objects.new("ref_eixo", me_); bpy.context.scene.collection.objects.link(o)
bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=RAIO, radius2=RAIO, depth=0.14); bm.to_mesh(me_); bm.free()
z = uw; x = z.orthogonal().normalized(); y = z.cross(x); o.matrix_world = Matrix.Translation(cw) @ Matrix((x, y, z)).transposed().to_4x4()
for ob in bpy.context.view_layer.objects: ob.hide_set(ob.name not in (R.name, M.name, "ref_eixo"))
P = globals().get("PREF", "113")
for v, yaw, pit in (("lado", 0, 0), ("frente", 90, 5), ("baixo", 0, -60), ("cima", 30, 60), ("pontas", 130, -20), ("costas", -90, 10)):
    foto_lib.render(f"{P}_{v}", tuple(cw), 0.22, yaw, pit, res=(600, 600))
o.hide_set(True)
for t in R.animation_data.nla_tracks: t.mute = False
