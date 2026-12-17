# 2B-reu: deixa a animação do réu ABERTA e TOCANDO no Blender visível para o Eduardo aprovar (timer próprio a 30 fps,
# como tools/skate_anim/mostrar_skate.py). Mostra a ação mestra reu_completo (Pegar → Girar ×2 → Arremessar → Puxar ×2).
import bpy, sys
from mathutils import Vector, Quaternion
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
ACAO = globals().get("ACAO", "reu_completo")
def ligar(ob, nome):
    a = bpy.data.actions.get(nome)
    if a is None or ob is None: return
    ob.animation_data_create(); ob.animation_data.action = a
    if len(a.slots): ob.animation_data.action_slot = a.slots[0]
ligar(G, ACAO)
ligar(bpy.data.objects.get("reu_pedra"), ACAO + "_pedra")
ligar(bpy.data.objects.get("reu_meada"), ACAO + "_meada")
lin = bpy.data.objects.get("reu_linha")
ligar(lin, ACAO + "_linha_obj")
if lin: ligar(lin.data, ACAO + "_linha")
for o in AV if "AV" in globals() else [o for o in bpy.data.objects if o.name.startswith("AvatarJogo_") and not o.hide_viewport]:
    for m in o.modifiers: m.show_viewport = True
sc.frame_start, sc.frame_end = 0, 222; sc.render.fps = 30; sc.frame_set(0)
if bpy.context.screen and bpy.context.screen.is_animation_playing:
    try: bpy.ops.screen.animation_cancel(restore_frame=False)
    except Exception: pass
w = bpy.context.window_manager.windows[0]
areas = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D']
grande = max(areas, key=lambda a: a.width * a.height); peq = [a for a in areas if a != grande]
# vista grande: corpo de 3/4 pela frente-direita; vista pequena: corpo + fio lá em cima
hips = G.matrix_world @ G.pose.bones["Hips"].head
for ar, (alvo, dirv, dist) in ((grande, (hips + Vector((0, 0, 0.25)), Vector((-0.75, -1.0, 0.25)), 3.0)),) + tuple(
        (a, (hips + Vector((0, -1.4, 2.6)), Vector((-1.0, -0.35, 0.10)), 8.5)) for a in peq[:1]):
    sp = ar.spaces.active; rv = sp.region_3d
    sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'
    rv.view_perspective = 'PERSP'; rv.view_location = alvo; rv.view_distance = dist
    rv.view_rotation = (-dirv.normalized()).to_track_quat('-Z', 'Y')
for n in ("teste_canal", "foto_ref", "reu_medida_corpo"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
_tm = sys.modules.setdefault("_reu_player", type(sys)("_reu_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
def tick():
    f = sc.frame_current + 1
    if f > sc.frame_end: f = sc.frame_start
    sc.frame_set(f)
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0
_tm.tick = tick
if globals().get("TOCAR", True): bpy.app.timers.register(tick, first_interval=0.2, persistent=True)
