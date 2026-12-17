import bpy
from mathutils import Vector
def bb(objs):
    mn = Vector((1e9,)*3); mx = Vector((-1e9,)*3)
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c); mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    return mn, mx
mod = [o for o in bpy.data.collections["Galinha_modelo"].objects if o.type == 'MESH']
ref = [o for o in bpy.data.collections["Galinha_rig_ref"].objects if o.type == 'MESH']
for nome, l in (("modelo", mod), ("ref", ref)):
    mn, mx = bb(l); print(nome, "min", [round(x,3) for x in mn], "max", [round(x,3) for x in mx], "tam", [round(x,3) for x in mx-mn])
for o in mod:
    mn, mx = bb([o]); print("  ", o.name, len(o.data.vertices), "v", [m.name for m in o.data.materials], [round(x,2) for x in mn], [round(x,2) for x in mx])
for o in ref: print("  ref", o.name, len(o.data.vertices), o.parent.name if o.parent else None, [m.name for m in o.modifiers])
arm = bpy.data.objects["Object_5.001"]
print("arm matriz escala", [round(x,4) for x in arm.matrix_world.to_scale()])
for b in arm.data.bones:
    h = arm.matrix_world @ b.head_local; t = arm.matrix_world @ b.tail_local
    print("  osso", b.name, "pai", b.parent.name if b.parent else "-", "cabeca", [round(x,3) for x in h], "ponta", [round(x,3) for x in t])
for i in bpy.data.images: print("img", i.name, i.size[:])
for m in bpy.data.materials:
    if m.users: print("mat", m.name, [n.image.name for n in m.node_tree.nodes if n.type=='TEX_IMAGE'] if m.node_tree else "")
