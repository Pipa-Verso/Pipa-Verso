ALVO="GuardaChuva"; DIST=0.45; QUADRO=18; SAIDA="D:/Pipa Verse/Pipa-Verse/tools/animacao/gta4_luta/fotos/gcm"; VISTAS=((0.0,-1.0,0.2),(1.0,0.0,0.1),(-0.7,-0.7,0.4),(0.3,0.4,0.9))
import bpy; bpy.data.objects["Genies"].animation_data.action = bpy.data.actions["andar_guarda_chuva"]; bpy.data.objects["GuardaChuva"].animation_data.action = bpy.data.actions["andar_guarda_chuva_guarda"]; bpy.context.scene.frame_set(18); CENTRO = tuple(bpy.data.objects["GuardaChuva"].matrix_world.translation)
import bpy
from mathutils import Vector
ALVO = globals().get("ALVO", "GuardaChuva"); SAIDA = globals().get("SAIDA", "D:/Pipa Verse/Pipa-Verse/tools/animacao/gta4_luta/fotos/gc")
DIST = globals().get("DIST", 1.6); VISTAS = globals().get("VISTAS", ((1.0, -1.0, 0.6), (0.0, -1.0, 0.0), (0.3, -0.4, -1.0)))
sc = bpy.context.scene
if "QUADRO" in globals(): sc.frame_set(globals()["QUADRO"])
o = bpy.data.objects[ALVO]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
salvo = (rv.view_location.copy(), rv.view_rotation.copy(), rv.view_distance, sp.shading.type, sp.overlay.show_overlays)
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
cen = globals().get("CENTRO") or (o.matrix_world @ (sum((Vector(b) for b in o.bound_box), Vector()) / 8))
sc.render.resolution_x, sc.render.resolution_y = 900, 900
for k, v in enumerate(VISTAS):
    rv.view_location = Vector(cen); rv.view_distance = DIST; rv.view_perspective = 'PERSP'
    rv.view_rotation = Vector(v).normalized().to_track_quat('Z', 'Y') if False else (-Vector(v)).normalized().to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=w, area=area, region=[r for r in area.regions if r.type == 'WINDOW'][0]):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(f"{SAIDA}_{k}.png")
rv.view_location, rv.view_rotation, rv.view_distance, sp.shading.type, sp.overlay.show_overlays = salvo
print("fotos:", len(VISTAS), SAIDA)
