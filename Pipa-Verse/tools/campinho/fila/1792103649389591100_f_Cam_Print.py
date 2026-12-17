CAM="Cam_Print"
# Foto do viewport pela câmera (material preview, sem overlays). Vars: CAM ('Cam_Print'|'Cam_Topo'), FOTO (nome)
import bpy, os
CAM = globals().get("CAM", "Cam_Print"); FOTO = globals().get("FOTO", CAM)
sc = bpy.context.scene; sc.camera = bpy.data.objects[CAM]
sc.eevee.taa_samples = 16
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active
sp.region_3d.view_perspective = 'CAMERA'
with bpy.context.temp_override(window=w, area=a, region=r, scene=sc):
    bpy.ops.render.opengl(view_context=True)
p = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\campinho\fotos", FOTO + ".png")
os.makedirs(os.path.dirname(p), exist_ok=True)
bpy.data.images["Render Result"].save_render(p)
print(p)
