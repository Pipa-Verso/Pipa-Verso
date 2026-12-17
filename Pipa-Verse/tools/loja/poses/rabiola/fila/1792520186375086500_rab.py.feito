import bpy
G = bpy.data.objects["Genies"]; a = bpy.data.actions["segurar_rabiola"]
import math
G.animation_data.action = a; G.animation_data.use_nla = False
bpy.context.scene.frame_set(0); m0 = {b.name: b.matrix.copy() for b in G.pose.bones}
bpy.context.scene.frame_set(30); d = max((m0[b.name].translation - b.matrix.translation).length + (m0[b.name].to_3x3() - b.matrix.to_3x3()).median_scale if False else (m0[b.name].translation - b.matrix.translation).length for b in G.pose.bones)
print("rabiola: maior desloc. de osso q0×q30 (m):", round(d, 6))
print([o.name for o in bpy.data.objects if o.name.startswith("rabiola") and (o.animation_data or o.parent)][:5], [o.name for o in bpy.data.objects if o.name.startswith("rabiola") and not o.visible_get()][:5])
