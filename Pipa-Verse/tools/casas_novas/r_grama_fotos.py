import bpy, os
from mathutils import Vector
R = r"D:\Pipa Verse\Pipa-Verse"; FOT = os.path.join(R, "tools", "casas_novas", "grama_mansao")
cena = bpy.context.scene; cam = cena.objects["CAM_foto"]
win = bpy.context.window_manager.windows[0]
area = max(win.screen.areas, key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]
sp = area.spaces[0]; sp.shading.type = 'MATERIAL'; sp.shading.use_scene_world = True; sp.shading.use_scene_lights = True
sp.overlay.show_overlays = False; sp.region_3d.view_perspective = 'CAMERA'
c = Vector((21.5, 0.6, 5.4))
def foto(nome, pos, alvo):
    cam.location = pos; cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    cena.render.filepath = os.path.join(FOT, nome + ".png")
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(write_still=True, view_context=True)
foto("comparacao_alto", c + Vector((0, -70, 55)), c)
foto("comparacao_perto", c + Vector((0, -42, 12)), c + Vector((0, 0, -3)))
foto("grama_altura_olho", Vector((57, -11, 3.5)), Vector((50, 4, 1.7)))
foto("grama_altura_olho_jogo", Vector((12, -11, 3.5)), Vector((5, 4, 1.7)))
foto("grama_chao_perto", Vector((40, -9, 3.4)), Vector((41.5, -5, 1.7)))
