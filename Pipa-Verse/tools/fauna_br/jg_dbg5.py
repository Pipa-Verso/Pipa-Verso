import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
for ac, f in (("jg_parado_a_APROVADA", 0), ("jg_andar", 5)):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(f); bpy.context.view_layer.update()
    s = [(pb.name, tuple(round(x, 3) for x in pb.scale)) for pb in arm.pose.bones if (pb.scale - pb.scale.__class__((1, 1, 1))).length > 0.01]
    print(ac, "ossos com escala ≠ 1:", len(s), s[:8])
    print("   Toes1_L mundo", tuple(round(x, 3) for x in (MW @ arm.pose.bones["Toes1_L_0223"].head)), "MiddleToe1_L", tuple(round(x, 3) for x in (MW @ arm.pose.bones["MiddleToe1_L_0231"].head)))
ac = bpy.data.actions["jg_andar"]
try: fcs = ac.layers[0].strips[0].channelbags[0].fcurves
except Exception: fcs = ac.fcurves
import collections
c = collections.Counter(fc.data_path.split(".")[-1] for fc in fcs); print("canais jg_andar:", c, "| quadros chave de Toes1:", [len(fc.keyframe_points) for fc in fcs if "Toes1_L_0223" in fc.data_path][:3])
