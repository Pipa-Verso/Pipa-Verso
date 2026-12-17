import bpy, collections
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
for q in (0, 96, 160):
    sc.frame_set(q); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    for o in col.all_objects:
        if o.type != 'MESH' or len(o.data.vertices) < 100: continue
        me = o.evaluated_get(dg).to_mesh(); ws = [o.matrix_world @ v.co for v in me.vertices]; o.evaluated_get(dg).to_mesh_clear()
        print(q, o.name, len(ws), "tamanho", [round(max(w[i] for w in ws) - min(w[i] for w in ws), 2) for i in range(3)])
ac = arm.animation_data.action
try: fcs = ac.layers[0].strips[0].channelbags[0].fcurves
except Exception: fcs = ac.fcurves
esc = collections.defaultdict(float)
for fc in fcs:
    if fc.data_path.endswith("scale"):
        vs = [k.co[1] for k in fc.keyframe_points]; b = fc.data_path.split('"')[1]; esc[b] = max(esc[b], max(abs(v) for v in vs), 1 / max(1e-6, min(abs(v) for v in vs)))
print("ossos com escala extrema:", sorted(((round(v, 1), k) for k, v in esc.items() if v > 3), reverse=True)[:15])
