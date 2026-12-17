# Importa o digo2 do jogo (o mesmo arquivo que o Unity usa) e mede o esqueleto contra o Genies.
import bpy
from mathutils import Vector
CAM = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Personagens\digo2\digo2.gltf"
if "Digo" not in bpy.data.collections:
    col = bpy.data.collections.new("Digo"); bpy.context.scene.collection.children.link(col)
col = bpy.data.collections["Digo"]
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=CAM)
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
arm = next(o for o in novos if o.type == 'ARMATURE'); arm.name = "Digo_rig"
print("novos:", [(o.name, o.type) for o in novos])
print("ossos:", len(arm.data.bones), [b.name for b in arm.data.bones][:70])
def alt(a):
    ms = [o for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == a]
    zs = [ (o.matrix_world @ Vector(c)).z for o in ms for c in o.bound_box]
    return min(zs), max(zs)
g = bpy.data.objects["Genies"]
print("Digo z:", alt(arm), "Genies z:", alt(g), "escala digo", arm.scale, arm.rotation_euler)
for n in ("Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "LeftArm", "LeftForeArm", "LeftHand", "Head"):
    b = arm.data.bones.get(n)
    if b: print("D", n, tuple(round(v, 3) for v in arm.matrix_world @ b.head_local), "len", round(b.length * arm.scale.x, 3))
print("Genies ossos:", [b.name for b in g.data.bones][:60])
