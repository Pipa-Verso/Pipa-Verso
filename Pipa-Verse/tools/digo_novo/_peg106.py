RAIO=0.0216
DESCE=0.030
AVANCA=0.012
PREF="106"
CUR={"Thumb": (20, 25, 25), "Index": (45, 60, 35), "Middle": (50, 65, 40), "Ring": (55, 70, 40), "Pinky": (60, 72, 40)}
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
import foto_lib; importlib.reload(foto_lib)
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
CUR = globals().get("CUR", {"Thumb": (35, 30, 30), "Index": (55, 75, 40), "Middle": (60, 80, 45), "Ring": (65, 85, 45), "Pinky": (70, 85, 45)})
print({k: tuple(round(x) for x in v) for k, v in CUR.items()})
zera(); dobrar_dedos("Left", CUR); bpy.context.view_layer.update()
# cilindro de referência no lugar do eixo
a0, u, npal, fdir = pegada_cilindro("Left"); a = mw @ (a0 + npal * globals().get('DESCE', 0.019) + fdir * globals().get('AVANCA', 0.010))
import bmesh
o = bpy.data.objects.get("ref_eixo")
if o is not None and abs(o.dimensions.x - 2 * globals().get("RAIO", 0.0106)) > 0.001: bpy.data.objects.remove(o); o = None
if o is None:
    me_ = bpy.data.meshes.new("ref_eixo"); o = bpy.data.objects.new("ref_eixo", me_); bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=globals().get('RAIO', 0.0106), radius2=globals().get('RAIO', 0.0106), depth=0.14); bm.to_mesh(me_); bm.free()
from mathutils import Matrix
z = (mw.to_3x3() @ u).normalized(); x = z.orthogonal().normalized(); y = z.cross(x)
o.matrix_world = Matrix.Translation(a) @ Matrix((x, y, z)).transposed().to_4x4(); o.hide_set(False)
for ob in bpy.context.view_layer.objects: ob.hide_set(ob.name not in (R.name, M.name, "ref_eixo"))
h = cab("LeftHand")
for v, yaw, pit in (("lado", 0, 0), ("frente", 90, 5), ("baixo", 0, -60), ("cima", 30, 60)):
    foto_lib.render(f"{globals().get('PREF', '101')}_{v}", (h.x + 0.07, h.y, h.z - 0.01), 0.22, yaw, pit, res=(600, 600))
o.hide_set(True)
for t in R.animation_data.nla_tracks: t.mute = False
