import bpy
from mathutils import Vector
arm = bpy.data.objects["Object_4"]; dg = bpy.context.evaluated_depsgraph_get()
bpy.data.objects["Icosphere"].hide_set(True)
for n in ("Object_7", "Object_9", "Object_44"):
    o = bpy.data.objects[n]; me = o.evaluated_get(dg).to_mesh(); vs = [o.matrix_world @ v.co for v in me.vertices]
    print(n, o.data.materials[0].name if o.data.materials else None, len(vs), "min", [round(min(v[i] for v in vs), 3) for i in range(3)], "max", [round(max(v[i] for v in vs), 3) for i in range(3)])
    o.evaluated_get(dg).to_mesh_clear()
print("escala arm", [round(x, 3) for x in arm.matrix_world.to_scale()], "rot", [round(x, 3) for x in arm.matrix_world.to_euler()])
for b in arm.data.bones:
    print(f"  {b.name:14s} pai {b.parent.name if b.parent else '-':14s} cab {tuple(round(x,3) for x in arm.matrix_world @ b.head_local)} ponta {tuple(round(x,3) for x in arm.matrix_world @ b.tail_local)}")
body = bpy.data.objects["Object_9"]; tot = {}
for v in body.data.vertices:
    for g in v.groups:
        nm = body.vertex_groups[g.group].name; s = tot.setdefault(nm, [Vector(), 0.0]); s[0] += (body.matrix_world @ v.co) * g.weight; s[1] += g.weight
for nm, (s, w) in sorted(tot.items()): print(f"  peso {nm:14s} centro {tuple(round(x,3) for x in s / w)} soma {w:.0f}")
for i in bpy.data.images: print("img", i.name, i.size[:])
for m in bpy.data.materials:
    if m.users and m.node_tree: print("mat", m.name, [f"{l.from_node.image.name}->{l.to_socket.name}" for l in m.node_tree.links if l.from_node.type == 'TEX_IMAGE'])
print("acoes", [a.name for a in bpy.data.actions])
