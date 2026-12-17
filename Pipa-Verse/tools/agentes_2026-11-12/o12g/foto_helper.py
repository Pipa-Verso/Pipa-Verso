# O12G — foto do viewport (material/opengl) por câmera própria; registra em bpy.app.driver_namespace['o12g_foto'].
import bpy, math, mathutils


def area3d():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                return w, a


def foto(path, alvo, dist, elev=25, azim=-35, lens=35, res=(1280, 800)):
    sc = bpy.context.scene
    cam = bpy.data.objects.get('CamFoto')
    if not cam:
        cd = bpy.data.cameras.new('CamFoto'); cam = bpy.data.objects.new('CamFoto', cd); sc.collection.objects.link(cam)
    cam.data.lens = lens; cam.data.clip_end = 3000
    t = mathutils.Vector(alvo); e = math.radians(elev); a = math.radians(azim)
    cam.location = t + mathutils.Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist
    cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
    w, a = area3d(); sp = a.spaces.active
    antes = sp.shading.type
    sp.shading.type = 'MATERIAL'; sp.region_3d.view_perspective = 'CAMERA'; sp.overlay.show_overlays = False
    reg = [r for r in a.regions if r.type == 'WINDOW'][0]
    with bpy.context.temp_override(window=w, area=a, region=reg):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images['Render Result'].save_render(path)
    sp.overlay.show_overlays = True; sp.region_3d.view_perspective = 'PERSP'; sp.shading.type = antes
    return path


bpy.app.driver_namespace['o12g_foto'] = foto
