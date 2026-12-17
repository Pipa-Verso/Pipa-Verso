# t02 rodada6-parado — fotos (viewport, opengl) de cada fase: geral de lado e de frente + zoom em cada pé no chão, cada mão na
# manopla, joelhos, cotovelos e pescoço. foto(acao, bike, f, alvo_osso_ou_ponto, nome, dist, yaw, pitch)
import bpy, math
from mathutils import Vector, Euler
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t02_manobras_bike1\rodada6_parado\fotos"
G = bpy.data.objects['Genies']; R = bpy.data.objects['BMX_Azul']; sc = bpy.context.scene
def _area():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D': return w, a, [r for r in a.regions if r.type == 'WINDOW'][0]
def foto(acao, bike, f, alvo, nome, dist=0.5, yaw=90, pitch=80):
    G.animation_data.action = bpy.data.actions[acao]
    R.animation_data.action = bpy.data.actions[bike] if bike else None
    if not bike: R.rotation_euler = (0, math.radians(2.0), 0)
    sc.frame_set(f); bpy.context.view_layer.update()
    if isinstance(alvo, str):
        p = G.matrix_world @ G.pose.bones[alvo].head
        if alvo.endswith('Foot'): p = Vector((p.x, p.y, 0.03))
    else: p = Vector(alvo)
    w, a, rg = _area(); sp = a.spaces[0]; r3 = sp.region_3d
    sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
    r3.view_perspective = 'PERSP'; r3.view_location = p; r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(pitch), 0, math.radians(yaw)), 'XYZ').to_quaternion()
    with bpy.context.temp_override(window=w, area=a, region=rg):
        bpy.ops.render.opengl(view_context=True)
    c = PASTA + "\\" + nome + ".png"; bpy.data.images['Render Result'].save_render(c); return c
