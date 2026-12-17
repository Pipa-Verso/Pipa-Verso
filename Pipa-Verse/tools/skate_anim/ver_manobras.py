# 18/10/2026 (v2) — Player das manobras de skate no Blender. Só TOCA as ações assadas vm_* (corpo, boneco, shape e corrimão já
# calculados e medidos por conferir_vm.py) — nada é girado/subido na hora, então o que aparece é exatamente o que foi conferido.
# Toca em sequência, 2× cada, com o nome em cima.
import bpy, sys
from mathutils import Vector, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]
AR = ["kickflip", "heelflip", "pop_shove_it", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip", "tre_flip",
      "laser_flip", "double_kickflip", "impossible", "nollie", "fs_180", "bs_180", "bigspin"]
ORDEM = [n for n in AR + ["manual", "nose_manual", "casper", "grind_50_50", "grind_5_0", "nosegrind", "smith", "feeble", "crooked",
                          "boardslide", "lipslide", "tailslide", "darkslide"] if bpy.data.actions.get("vm_" + n)]
for n in ("Bola", "Celular", "Lata"):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(True)
trilho = bpy.data.objects.get("_Ver_Trilho")
tx = bpy.data.objects.get("_Nome_Anim")
if tx is None:
    cu = bpy.data.curves.new("_Nome_Anim", 'FONT'); tx = bpy.data.objects.new("_Nome_Anim", cu); sc.collection.objects.link(tx)
tx.hide_set(False); tx.data.size = 0.16; tx.data.align_x = 'CENTER'
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; rv.view_perspective = 'PERSP'
_tm = sys.modules.setdefault("_skate_player", type(sys)("_skate_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = "__ver__"; _tm.i = -1; _tm.voltas = 0


def trocar():
    _tm.i = (_tm.i + 1) % len(ORDEM); nome = ORDEM[_tm.i]; _tm.voltas = 0
    a = bpy.data.actions["vm_" + nome]
    G.animation_data.action = a; SK.animation_data.action = bpy.data.actions["vm_" + nome + "_skate"]
    sc.frame_start, sc.frame_end = 0, int(a.frame_range[1]); sc.frame_set(0); bpy.context.view_layer.update()
    tm = a.get('trilho')
    if trilho:
        trilho.hide_set(not tm)
        if tm: trilho.matrix_world = Matrix([tm[0:4], tm[4:8], tm[8:12], tm[12:16]])
    tx.data.body = f"{_tm.i + 1}/{len(ORDEM)}  {nome.replace('_', ' ').upper()}"
    h = G.matrix_world @ G.pose.bones['Hips'].head
    rv.view_location = Vector((h.x, h.y, 0.9 if not tm else 1.3)); rv.view_distance = 4.2 if not tm else 5.5
    tx.rotation_euler = rv.view_rotation.to_euler()


def tick():
    if _tm.acao != "__ver__": return None
    f = sc.frame_current + 1
    if f > sc.frame_end:
        _tm.voltas += 1
        if _tm.voltas >= 2: trocar(); return 1.0 / 30.0
        f = sc.frame_start
    sc.frame_set(f); bpy.context.view_layer.update()
    h = G.matrix_world @ G.pose.bones['Hips'].head; tx.location = h + Vector((0, 0, 1.0))
    if trilho and not trilho.hide_get(): rv.view_location = Vector((h.x, h.y, rv.view_location.z))
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0


trocar(); _tm.tick = tick; bpy.app.timers.register(tick, first_interval=0.1, persistent=True)
print("tocando", len(ORDEM), "manobras:", ORDEM)
