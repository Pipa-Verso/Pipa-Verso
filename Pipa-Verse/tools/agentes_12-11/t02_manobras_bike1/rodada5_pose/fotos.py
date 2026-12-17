# fotos em zoom do pé no pedal (lado de fora de cada pé), por fase, ANTES (aprovada) e DEPOIS (_PEDAL1311).
import bpy, math
from mathutils import Vector, Quaternion, Euler
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t02_manobras_bike1\rodada5_pose\fotos"
G = bpy.data.objects['Genies']; R = bpy.data.objects['BMX_Azul']; sc = bpy.context.scene
def _area():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D': return w, a, [r for r in a.regions if r.type == 'WINDOW'][0]
def foto(acao, bike, f, lado, nome, dist=0.42):
    G.animation_data.action = bpy.data.actions[acao]; R.animation_data.action = bpy.data.actions[bike] if bike else None
    if not bike: R.location = (G.location.x, G.location.y, 0); R.rotation_euler = (0, 0, 0)
    sc.frame_set(f); bpy.context.view_layer.update()
    ped = bpy.data.objects['Pedal' if lado == 'Left' else 'Pedal.001']; alvo = ped.matrix_world.translation.copy() + Vector((0, 0, 0.03))
    w, a, rg = _area(); sp = a.spaces[0]; r3 = sp.region_3d
    sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
    r3.view_perspective = 'PERSP'; r3.view_location = alvo; r3.view_distance = dist
    yaw = math.radians(90 if lado == 'Left' else -90)    # olhando de fora (x+ = esquerda da bike)
    r3.view_rotation = Euler((math.radians(78), 0, yaw), 'XYZ').to_quaternion()
    with bpy.context.temp_override(window=w, area=a, region=rg):
        bpy.ops.render.opengl(view_context=True)
    img = bpy.data.images['Render Result']; caminho = PASTA + "\\" + nome + ".png"
    img.save_render(caminho); return caminho
