import bpy, collections
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
sc.frame_set(288); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
for o in [x for x in col.all_objects if x.type == 'MESH' and len(x.data.vertices) > 100]:
    me = o.evaluated_get(dg).to_mesh(); c = collections.Counter()
    for v in me.vertices:
        if (o.matrix_world @ v.co).length > 1.5:
            gs = o.data.vertices[v.index].groups
            for e in gs:
                if e.weight > 0.05: c[o.vertex_groups[e.group].name] += 1
    o.evaluated_get(dg).to_mesh_clear(); print(o.name, c.most_common(6))
big = []
for pb in arm.pose.bones:
    if pb.location.length > 0.5: big.append((round(pb.location.length, 2), pb.name))
print("ossos com deslocamento grande no q48:", sorted(big, reverse=True)[:12])
