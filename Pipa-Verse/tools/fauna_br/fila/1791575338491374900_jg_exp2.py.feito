import bpy, collections
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
o = [x for x in col.all_objects if x.type == 'MESH' and len(x.data.vertices) == 12656][0]
sc.frame_set(96); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = o.evaluated_get(dg).to_mesh()
c = collections.Counter(); 
for v in me.vertices:
    w = o.matrix_world @ v.co
    if w.length > 1.5:
        gs = o.data.vertices[v.index].groups
        if gs: c[o.vertex_groups[max(gs, key=lambda e: e.weight).group].name] += 1
o.evaluated_get(dg).to_mesh_clear(); print("vértices voando por osso:", c.most_common(8))
for n, _ in c.most_common(4):
    pb = arm.pose.bones[n]; print(n, "loc", tuple(round(x, 3) for x in pb.location), "rot", tuple(round(x, 3) for x in pb.rotation_quaternion), "esc", tuple(round(x, 3) for x in pb.scale), "mundo", tuple(round(x, 2) for x in (arm.matrix_world @ pb.head)))
