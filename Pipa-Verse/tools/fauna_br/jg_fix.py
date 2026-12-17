import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
ac = arm.animation_data.action
try: cb = ac.layers[0].strips[0].channelbags[0]; fcs = cb.fcurves
except Exception: cb = None; fcs = ac.fcurves
rem = [fc for fc in fcs if "Blink" in fc.data_path]
for fc in rem: (cb.fcurves if cb else ac.fcurves).remove(fc)
for pb in arm.pose.bones:
    if "Blink" in pb.name: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
print("curvas removidas", len(rem))
o = [x for x in col.all_objects if x.type == 'MESH' and len(x.data.vertices) == 12656][0]
pior = (0, 0)
for q in range(0, 353, 4):
    sc.frame_set(q); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    for m in [x for x in col.all_objects if x.type == 'MESH' and len(x.data.vertices) > 100]:
        me = m.evaluated_get(dg).to_mesh(); r = max((m.matrix_world @ v.co).length for v in me.vertices); m.evaluated_get(dg).to_mesh_clear()
        if r > pior[0]: pior = (r, q)
print("maior distância de um vértice à origem em toda a animação: %.2f m (q%d)" % pior)
bpy.ops.wm.save_mainfile()
