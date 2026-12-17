# Para o player e tira fotos do viewport (corpo inteiro + zoom no braço direito e esquerdo) em 4 fases de cada ação.
import bpy, sys
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\fotos\olhar"
_tm = sys.modules.get("_bq_player")
if _tm: _tm.acao = None
G = bpy.data.objects["Genies"]; BO = bpy.data.objects["BolaBasquete"]; sc = bpy.context.scene; P = G.pose.bones
tx = bpy.data.objects.get("_Nome_Anim")
if tx: tx.hide_set(True)
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False
ROT = Vector((-0.8, -0.75, 0.3)).normalized().to_track_quat('Z', 'Y')
def foto(nome, centro, dist):
    rv.view_rotation = ROT; rv.view_location = centro; rv.view_distance = dist
    area.tag_redraw(); bpy.ops.wm.redraw_timer(type='DRAW_WIN_SWAP', iterations=1)
    with bpy.context.temp_override(window=w, area=area):
        bpy.ops.screen.screenshot_area(filepath=PASTA + "\\" + nome + ".png")
for a in ["bq_drible_parado","bq_drible_andando","bq_arremesso","bq_bandeja","bq_passe_peito"]:
    G.animation_data.action = bpy.data.actions[a]; BO.animation_data.action = bpy.data.actions.get("bola_" + a)
    n = int(bpy.data.actions[a].frame_range[1])
    for k, f in enumerate((0, n // 4, n // 2, 3 * n // 4)):
        sc.frame_set(f); W = G.matrix_world
        foto(f"{a}_{k}_corpo", W @ P['Spine'].head, 2.6)
        foto(f"{a}_{k}_bracoD", W @ P['RightForeArm'].head, 0.75)
        foto(f"{a}_{k}_bracoE", W @ P['LeftForeArm'].head, 0.75)
print("fotos ok")
