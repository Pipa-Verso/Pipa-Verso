# Toca o drible andando em laço, com o boneco e a bola avançando na velocidade do passo (o clipe é no lugar / esteira),
# 3 ciclos para a frente e volta ao início. Timer a 30 fps.
import bpy, sys
from mathutils import Vector
ACAO = "bq_drible_andando"; V = 0.44 * (1.29 / 1.70) / (0.6 * 36)     # m por quadro (ESTEIRA do gerador)
G = bpy.data.objects["Genies"]; BO = bpy.data.objects["BolaBasquete"]; sc = bpy.context.scene; P = G.pose.bones
G.animation_data.action = bpy.data.actions[ACAO]; BO.animation_data.action = bpy.data.actions["bola_" + ACAO]
sc.frame_start, sc.frame_end = 0, 35; sc.render.fps = 30; sc.frame_set(0)
W = G.matrix_world; r = (W @ P['RightUpLeg'].head) - (W @ P['LeftUpLeg'].head); r.z = 0; r.normalize()
FWD = Vector((0, 0, 1)).cross(r).normalized()
G.delta_location = (0, 0, 0); BO.delta_location = (0, 0, 0)
sc.frame_set(0); t0 = G.matrix_world @ P['LeftToeBase'].head; sc.frame_set(11); t1 = G.matrix_world @ P['LeftToeBase'].head; sc.frame_set(0)
dd = t0 - t1; dd.z = 0; FWD = dd.normalized(); V = dd.length / 11.0                                          # velocidade medida no pé apoiado (o chão da esteira)
W = G.matrix_world
tx = bpy.data.objects.get("_Nome_Anim")
if tx: tx.hide_set(False); tx.data.body = "DRIBLE ANDANDO (novo)"
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; rv.view_perspective = 'PERSP'
hips = W @ P['Hips'].head
rv.view_rotation = (FWD.cross(Vector((0, 0, 1))) * -1 + FWD * 0.35 + Vector((0, 0, 0.25))).normalized().to_track_quat('Z', 'Y')
rv.view_location = hips + FWD * (V * 108 / 2) + Vector((0, 0, 0.1)); rv.view_distance = 4.2
if tx: tx.location = hips + FWD * (V * 108 / 2) + Vector((0, 0, 1.0)); tx.rotation_euler = rv.view_rotation.to_euler()
_tm = sys.modules.setdefault("_bq_player", type(sys)("_bq_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = ACAO; _tm.n = 0
def tick():
    if _tm.acao != ACAO:
        G.delta_location = (0, 0, 0); BO.delta_location = (0, 0, 0); return None
    _tm.n = (_tm.n + 1) % 108; f = _tm.n % 36
    off = FWD * (V * _tm.n); G.delta_location = off; BO.delta_location = off
    sc.frame_set(f)
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0
_tm.tick = tick; bpy.app.timers.register(tick, first_interval=0.1, persistent=True)
print("tocando", ACAO, "avançando", round(V * 30, 3), "m/s")
