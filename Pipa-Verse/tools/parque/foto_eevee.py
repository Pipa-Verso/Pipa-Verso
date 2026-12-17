import bpy, os, math
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\parque\fotos"
def luz():
    sc = bpy.context.scene
    sol = bpy.data.objects.get("Sol_foto")
    if sol is None:
        ld = bpy.data.lights.new("Sol_foto", 'SUN'); sol = bpy.data.objects.new("Sol_foto", ld); sc.collection.objects.link(sol)
    sol.data.energy = 5.0; sol.data.color = (1.0, 0.9, 0.78); sol.data.angle = math.radians(1.5)
    sol.rotation_euler = (math.radians(55), 0, math.radians(-35))
    w = sc.world or bpy.data.worlds.new("Ceu"); sc.world = w; w.use_nodes = True
    nt = w.node_tree; bg = nt.nodes.get("Background")
    bg.inputs[0].default_value = (0.42, 0.62, 0.9, 1); bg.inputs[1].default_value = 0.55
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 16
    sc.render.resolution_x, sc.render.resolution_y = 1600, 900
    sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.3
def foto(nome, pos, alvo, lente=28, orto=None):
    luz(); sc = bpy.context.scene
    cam = bpy.data.objects.get("Cam_foto")
    if cam is None:
        cd = bpy.data.cameras.new("Cam_foto"); cam = bpy.data.objects.new("Cam_foto", cd); sc.collection.objects.link(cam)
    cam.data.clip_start = 0.3; cam.data.clip_end = 3000
    if orto: cam.data.type = 'ORTHO'; cam.data.ortho_scale = orto
    else: cam.data.type = 'PERSP'; cam.data.lens = lente
    cam.location = Vector(pos); cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    w = bpy.context.window_manager.windows[0]
    area = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
    reg = [x for x in area.regions if x.type == 'WINDOW'][0]
    sp = area.spaces[0]
    sp.shading.type = 'MATERIAL'; sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True
    sp.overlay.show_overlays = False
    sp.region_3d.view_perspective = 'CAMERA'
    for _ in range(PASSES):
        with bpy.context.temp_override(window=w, area=area, region=reg):
            bpy.ops.render.opengl(view_context=True)
    cam_path = os.path.join(PASTA, nome + ".png")
    bpy.data.images["Render Result"].save_render(cam_path)
    return cam_path
PASSES = 2
