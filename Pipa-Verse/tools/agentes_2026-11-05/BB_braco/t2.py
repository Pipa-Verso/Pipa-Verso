import bpy
f = bpy.data.objects["foto_ref"]; G = bpy.data.objects["Genies"]
print("foto scale", f.scale, "dims", f.dimensions, "parent", f.parent, "verts", [tuple(round(c,4) for c in v.co) for v in f.data.vertices][:8], "rotmode", f.rotation_mode)
print("G", G.matrix_world, G.scale)
fa = bpy.data.actions["segurar_foto_APROVADA_foto"]
for c in fa.layers[0].strips[0].channelbags[0].fcurves if hasattr(fa,'layers') and fa.layers else fa.fcurves:
    print(c.data_path, c.array_index, round(c.evaluate(0),4))
print(f.animation_data.action if f.animation_data else None)
