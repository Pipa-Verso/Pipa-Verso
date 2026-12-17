import bpy, os
from mathutils import Vector
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\fotos"
sc = bpy.context.scene; cam = bpy.data.objects["EP_cam"]; cam.data.lens = 16; cam.data.clip_start = 0.01
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == "VIEW_3D"); win = bpy.context.window_manager.windows[0]
sp = area.spaces.active; sp.shading.type = "MATERIAL"; sp.overlay.show_overlays = False; sp.region_3d.view_perspective = "CAMERA"
reg = next(r for r in area.regions if r.type == "WINDOW"); sc.camera = cam
R = bpy.data.objects["Veiculo_Onibus"].matrix_world
for tag, pos, alvo in (("cab_atras", Vector((-0.4, 3.6, 2.1)), Vector((-0.7, 5.6, 1.1))), ("cab_lado", Vector((0.5, 5.0, 1.9)), Vector((-0.9, 5.3, 1.0)))):
    cam.location = R @ pos; cam.rotation_euler = ((R @ alvo) - cam.location).to_track_quat("-Z", "Y").to_euler()
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(SAIDA, f"bus_{tag}.png"))
sp.overlay.show_overlays = True; sp.region_3d.view_perspective = "PERSP"; cam.data.lens = 50
print("ok")
