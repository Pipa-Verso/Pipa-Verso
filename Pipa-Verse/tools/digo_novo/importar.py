# Traz o Digo.glb do Eduardo (sem esqueleto) para a coleção "Digo_novo", ao lado do Digo atual, e mede.
import bpy, sys, importlib
from mathutils import Vector
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
col = bpy.data.collections.get("Digo_novo")
if col is None:
    col = bpy.data.collections.new("Digo_novo"); bpy.context.scene.collection.children.link(col)
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=r"D:/Pipa Verse/Pipa-Verse/Digo 3D Original/Digo.glb")
    for o in set(bpy.data.objects) - antes:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
novo = [o for o in col.objects if o.type == 'MESH'][0]; novo.name = "Digo_novo_malha"
# fica longe da cena da bike para medir e fotografar sozinho
novo.location = (0, 0, 0)
bpy.context.view_layer.update()
vs = [novo.matrix_world @ Vector(c) for c in novo.bound_box]
mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
print("malha", novo.name, "verts", len(novo.data.vertices), "faces", len(novo.data.polygons), "rot", tuple(round(a,3) for a in novo.rotation_euler))
print("min", mn, "max", mx, "tam", mx - mn)
for m in novo.data.materials:
    print("mat", m.name, [ (n.type, n.image.name if getattr(n,'image',None) else '', n.image.size[:] if getattr(n,'image',None) else '') for n in m.node_tree.nodes if n.type=='TEX_IMAGE'])
# esconde o resto para a foto
for o in bpy.context.view_layer.objects: o.hide_set(o.name != novo.name)
c = (mn + mx) / 2
foto_lib.foto("00_frente", c, 3.2, 0, 0)
foto_lib.foto("00_lado", c, 3.2, 90, 0)
foto_lib.foto("00_costas", c, 3.2, 180, 0)
