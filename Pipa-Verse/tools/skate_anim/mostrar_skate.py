# Mostra uma animação do skate no Blender visível: põe a ação no Genies e no Skate, ajusta o intervalo e toca em laço.
# 14/10: animation_play pela fila não ficava tocando (janela estava minimizada) → usa um timer próprio que avança os quadros a 30 fps.
import bpy
ACAO = globals().get("ACAO", "sk_curva")
G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]; sc = bpy.context.scene
for n in ("Bola", "Celular", "Lata"):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(True)
a = bpy.data.actions.get(ACAO); b = bpy.data.actions.get(ACAO + "_skate")
if G.animation_data is None: G.animation_data_create()
if SK.animation_data is None: SK.animation_data_create()
G.animation_data.action = a; SK.animation_data.action = b
sc.frame_start, sc.frame_end = 0, int(a.frame_range[1]); sc.render.fps = 30; sc.frame_set(0)
if bpy.context.screen and bpy.context.screen.is_animation_playing:
    try: bpy.ops.screen.animation_cancel(restore_frame=False)
    except Exception: pass
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'
hips = (G.matrix_world @ G.pose.bones['Hips'].head); rv.view_location = hips; rv.view_distance = 3.0; rv.view_perspective = 'PERSP'
# timer de reprodução (um só, trocado a cada chamada)
import sys
_tm = sys.modules.setdefault("_skate_player", type(sys)("_skate_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = ACAO
def tick():
    if _tm.acao != ACAO: return None
    f = sc.frame_current + 1
    if f > sc.frame_end: f = sc.frame_start
    sc.frame_set(f)
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0
_tm.tick = tick; bpy.app.timers.register(tick, first_interval=0.1, persistent=True)
print("tocando", ACAO, "q0–", sc.frame_end, "(timer 30 fps)")
