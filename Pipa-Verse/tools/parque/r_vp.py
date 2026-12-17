import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            for sp in a.spaces:
                if sp.type == 'VIEW_3D': sp.shading.color_type = 'TEXTURE'; sp.clip_start = 0.5
# cor sólida verde para as folhas (o modo textura usa a imagem com alfa)
for n, c in (("mata_folha_A", (0.18, 0.38, 0.08, 1)), ("mata_folha_B", (0.2, 0.42, 0.09, 1))):
    m = bpy.data.materials.get(n)
    if m: m.diffuse_color = c; m.blend_method = 'CLIP' if hasattr(m, "blend_method") else None
print("ok")
