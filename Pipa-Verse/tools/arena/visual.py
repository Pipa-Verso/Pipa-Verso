# Ajuste visual: liga a textura da palmeira (a mesma do Unity, Cenario/palmeira/palmeira_tex0.png) com recorte de alfa,
# folhagens com alfa, cores em "Standard" e viewport em Material Preview.
import bpy
TEX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\palmeira\palmeira_tex0.png"


def com_alfa(m, img=None):
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    tex = next((n for n in nt.nodes if n.type == 'TEX_IMAGE'), None)
    if tex is None and img is not None:
        tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img; tex.location = (-400, 200)
    if tex is None: return
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    nt.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
    try: m.blend_method = 'CLIP'
    except Exception: pass
    try: m.surface_render_method = 'DITHERED'
    except Exception: pass


img = bpy.data.images.load(TEX, check_existing=True)
for m in bpy.data.materials:
    if m.name.startswith("Palm_Tree"):
        com_alfa(m, img); m.diffuse_color = (0.35, 0.55, 0.22, 1)
    elif m.name.startswith("mata_folha"):
        com_alfa(m); m.diffuse_color = (0.30, 0.52, 0.20, 1)
sc = bpy.context.scene
sc.view_settings.view_transform = 'Standard'
sc.view_settings.look = 'None'
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            s = a.spaces[0]
            s.shading.type = 'MATERIAL'
            s.shading.use_scene_world = False
            s.shading.studio_light = 'forest.exr' if 'forest.exr' in [x.name for x in bpy.context.preferences.studio_lights] else s.shading.studio_light
            s.shading.studiolight_intensity = 0.75
            s.shading.studiolight_background_alpha = 0.0
            s.overlay.show_floor = False
            s.overlay.show_axis_x = False; s.overlay.show_axis_y = False
            a.tag_redraw()
print("visual ok")
