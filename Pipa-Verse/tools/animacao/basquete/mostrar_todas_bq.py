# Toca as animações do basquete em sequência (cada uma 2 vezes), com o nome em texto 3D acima do boneco. Timer a 30 fps.
import bpy, sys
from mathutils import Vector
ORDEM = globals().get("ORDEM_BQ") or [("bq_drible_parado", "1 DRIBLE PARADO"), ("bq_drible_andando", "2 DRIBLE ANDANDO"), ("bq_arremesso", "3 ARREMESSO"),
         ("bq_bandeja", "4 BANDEJA"), ("bq_passe_peito", "5 PASSE DE PEITO")]
G = bpy.data.objects["Genies"]; BO = bpy.data.objects["BolaBasquete"]; sc = bpy.context.scene
for n in ("Tabela", "Aro"):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(False)
if BO.animation_data is None: BO.animation_data_create()
G.animation_data.use_nla = False
tx = bpy.data.objects.get("_Nome_Anim")
if tx: tx.hide_set(False)
if tx is None:
    cu = bpy.data.curves.new("_Nome_Anim", 'FONT'); tx = bpy.data.objects.new("_Nome_Anim", cu); sc.collection.objects.link(tx)
tx.data.size = 0.16; tx.data.align_x = 'CENTER'
sc.frame_set(0); hips = G.matrix_world @ G.pose.bones['Hips'].head
tx.location = hips + Vector((0, 0, 1.05))
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((-0.8, -0.75, 0.3)).normalized().to_track_quat('Z', 'Y')
rv.view_location = hips + Vector((0, 0.6, 0.45)); rv.view_distance = 4.6
tx.rotation_euler = rv.view_rotation.to_euler()
if bpy.context.screen and bpy.context.screen.is_animation_playing:
    try: bpy.ops.screen.animation_cancel(restore_frame=False)
    except Exception: pass
_tm = sys.modules.setdefault("_bq_player", type(sys)("_bq_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = "__todas__"; _tm.i = -1; _tm.voltas = 0
def trocar():
    _tm.i = (_tm.i + 1) % len(ORDEM); nome, rot = ORDEM[_tm.i]
    a = bpy.data.actions[nome]; G.animation_data.action = a; BO.animation_data.action = bpy.data.actions.get("bola_" + nome)
    sc.frame_start, sc.frame_end = 0, int(a.frame_range[1]); sc.render.fps = 30; sc.frame_set(0); _tm.voltas = 0
    tx.data.body = rot
def tick():
    if _tm.acao != "__todas__": return None
    f = sc.frame_current + 1
    if f > sc.frame_end:
        _tm.voltas += 1
        if _tm.voltas >= 2: trocar(); return 1.0 / 30.0
        f = sc.frame_start
    sc.frame_set(f)
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0
trocar(); _tm.tick = tick; bpy.app.timers.register(tick, first_interval=0.1, persistent=True)
print("tocando as 5 do basquete em sequência")
