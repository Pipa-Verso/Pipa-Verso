import bpy, bmesh, math
from mathutils import Vector
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; ac = arm.animation_data.action; arm.animation_data.action = None
for pb in arm.pose.bones: pb.rotation_mode = 'XYZ'; pb.location = (0, 0, 0); pb.rotation_euler = (0, 0, 0)
arm.pose.bones["orelha.E"].rotation_euler = tuple(math.radians(x) for x in (-50, 30, 0)); arm.pose.bones["orelha.D"].rotation_euler = tuple(math.radians(x) for x in (-50, -30, 0))
bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
bm = bmesh.new(); bm.from_mesh(g.data); bm.verts.ensure_lookup_table(); r = []
grp = lambda v: sorted(((g.vertex_groups[x.group].name, round(x.weight, 3)) for x in v.groups), key=lambda t: -t[1])[:4]
for v in bm.verts:
    if v.co.y > -0.5 or v.co.z < 0.6: continue
    nv = [e.other_vert(v).index for e in v.link_edges]
    if not nv: continue
    m0 = sum((g.data.vertices[j].co for j in nv), Vector()) / len(nv); m1 = sum((me.vertices[j].co for j in nv), Vector()) / len(nv)
    d = ((me.vertices[v.index].co - m1) - (v.co - m0)).length
    r.append((round(d * 1000, 1), v.index, len(nv), tuple(round(c, 3) for c in v.co), grp(g.data.vertices[v.index])))
r.sort(reverse=True)
for x in r[:10]: print(x)
g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); bm.free()
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (1, 0, 0, 0)
arm.animation_data.action = ac
