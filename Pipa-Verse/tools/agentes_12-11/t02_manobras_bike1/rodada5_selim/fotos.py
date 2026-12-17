# t02 rodada5-selim — fotos em zoom (viewport do Blender aberto, opengl view_context) por fase.
import bpy, math
from mathutils import Vector, Euler
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t02_manobras_bike1\rodada5_selim\fotos"
G = bpy.data.objects['Genies']; R = bpy.data.objects['BMX_Azul']; sc = bpy.context.scene
def _area():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D': return w, a, [r for r in a.regions if r.type == 'WINDOW'][0]
def ligar(acao, bike=None):
    G.animation_data.action = bpy.data.actions[acao]
    if G.animation_data.action_slot is None: G.animation_data.action_slot = G.animation_data.action.slots[0]
    R.animation_data_create(); R.animation_data.action = bpy.data.actions[bike] if bike else None
    if bike and R.animation_data.action_slot is None: R.animation_data.action_slot = R.animation_data.action.slots[0]
    if not bike: R.location = (G.location.x, G.location.y, 0); R.rotation_euler = (0, 0, 0)
def foto(f, alvo, pitch, yaw, dist, nome):
    sc.frame_set(f); bpy.context.view_layer.update()
    w, a, rg = _area(); sp = a.spaces[0]; r3 = sp.region_3d
    sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
    r3.view_perspective = 'PERSP'; r3.view_location = alvo; r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(pitch), 0, math.radians(yaw)), 'XYZ').to_quaternion()
    with bpy.context.temp_override(window=w, area=a, region=rg):
        bpy.ops.render.opengl(view_context=True)
    caminho = PASTA + "\\" + nome + ".png"; bpy.data.images['Render Result'].save_render(caminho); return caminho
def W(n): return bpy.data.objects[n].matrix_world.translation.copy()
