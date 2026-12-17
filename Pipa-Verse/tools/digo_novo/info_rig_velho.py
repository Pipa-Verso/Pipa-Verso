import bpy
from mathutils import Vector
D = bpy.data.objects["Digo_rig"]; C = bpy.data.objects["char1.001"]
print("Digo_rig mw", D.matrix_world.translation, D.matrix_world.to_scale(), "ossos", len(D.data.bones))
for b in D.data.bones: print(b.name, "pai", b.parent.name if b.parent else "-", "con", b.use_connect, "h", tuple(round(x,3) for x in D.matrix_world @ b.head_local), "t", tuple(round(x,3) for x in D.matrix_world @ b.tail_local), "def", b.use_deform)
vs = [C.matrix_world @ v.co for v in C.data.vertices]
print("char1 verts", len(vs), "min", Vector((min(v.x for v in vs),min(v.y for v in vs),min(v.z for v in vs))), "max", Vector((max(v.x for v in vs),max(v.y for v in vs),max(v.z for v in vs))))
print("grupos", [g.name for g in C.vertex_groups])
print("mods", [(m.type, getattr(m,'object',None)) for m in C.modifiers], "pai", C.parent)
