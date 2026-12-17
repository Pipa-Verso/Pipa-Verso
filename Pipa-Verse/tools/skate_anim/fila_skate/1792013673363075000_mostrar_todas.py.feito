# Toca as cinco animações do skate em sequência (cada uma 2 vezes), com o nome em texto 3D acima do boneco. Timer a 30 fps.
import bpy, sys
from mathutils import Vector
ORDEM = [("sk_deslizar", "1 DESLIZAR"), ("sk_remar", "2 REMAR"), ("sk_curva", "3 CURVA"), ("sk_ollie", "4 OLLIE"), ("sk_frear_descer", "5 FREAR E DESCER")]
G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]; sc = bpy.context.scene
for n in ("Bola", "Celular", "Lata"):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(True)
if G.animation_data is None: G.animation_data_create()
if SK.animation_data is None: SK.animation_data_create()
# texto 3D com o nome
tx = bpy.data.objects.get("_Nome_Anim")
if tx is None:
    cu = bpy.data.curves.new("_Nome_Anim", 'FONT'); tx = bpy.data.objects.new("_Nome_Anim", cu); sc.collection.objects.link(tx)
tx.data.size = 0.18; tx.data.align_x = 'CENTER'
hips = G.matrix_world @ G.pose.bones['Hips'].head
tx.location = hips + Vector((0, 0, 1.15)); tx.rotation_euler = (1.5708, 0, 0)
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; rv.view_location = hips + Vector((0, 0, 0.3)); rv.view_distance = 3.4; rv.view_perspective = 'PERSP'
tx.rotation_euler = rv.view_rotation.to_euler()                      # texto de frente para a câmera
_tm = sys.modules.setdefault("_skate_player", type(sys)("_skate_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = "__todas__"; _tm.i = -1; _tm.voltas = 0
def trocar():
    _tm.i = (_tm.i + 1) % len(ORDEM); nome, rot = ORDEM[_tm.i]
    a = bpy.data.actions.get(nome); b = bpy.data.actions.get(nome + "_skate")
    G.animation_data.action = a; SK.animation_data.action = b
    sc.frame_start, sc.frame_end = 0, int(a.frame_range[1]); sc.frame_set(0); _tm.voltas = 0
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
print("tocando as 5 em sequência")
