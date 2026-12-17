# Toca a base de defesa (2 voltas) e o deslize lateral (3 ciclos andando de lado na velocidade medida no pé apoiado), em laço.
import bpy, sys
from mathutils import Vector
G = bpy.data.objects["Genies"]; BO = bpy.data.objects["BolaBasquete"]; sc = bpy.context.scene; P = G.pose.bones
G.delta_location = (0, 0, 0); BO.delta_location = (0, 0, 0)
G.animation_data.action = bpy.data.actions["bq_deslize_lateral"]
sc.frame_set(0); t0 = G.matrix_world @ P['RightToeBase'].head; sc.frame_set(8); t1 = G.matrix_world @ P['RightToeBase'].head
dd = t0 - t1; dd.z = 0; LADO = dd.normalized(); V = dd.length / 8.0          # o pé direito está apoiado de q0 a q11
ORDEM = [("bq_base_defesa", "BASE DE DEFESA", 2, 0.0), ("bq_deslize_lateral", "DESLIZE LATERAL", 3, V)]
tx = bpy.data.objects.get("_Nome_Anim")
if tx: tx.hide_set(False)
sc.frame_set(0); hips = G.matrix_world @ P['Hips'].head
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; rv.view_perspective = 'PERSP'
fr = LADO.cross(Vector((0, 0, -1))).normalized()                               # frente do jogador
rv.view_rotation = (fr + LADO * 0.35 + Vector((0, 0, 0.25))).normalized().to_track_quat('Z', 'Y')
rv.view_location = hips + LADO * (V * 48 / 2); rv.view_distance = 4.4
if tx: tx.location = hips + LADO * (V * 48 / 2) + Vector((0, 0, 1.0)); tx.rotation_euler = rv.view_rotation.to_euler()
_tm = sys.modules.setdefault("_bq_player", type(sys)("_bq_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = "__defesa__"; _tm.i = -1; _tm.n = 0
def trocar():
    _tm.i = (_tm.i + 1) % len(ORDEM); nome, rot, voltas, v = ORDEM[_tm.i]
    a = bpy.data.actions[nome]; G.animation_data.action = a; BO.animation_data.action = bpy.data.actions.get("bola_" + nome)
    _tm.N = int(a.frame_range[1]); _tm.total = _tm.N * voltas; _tm.v = v; _tm.n = 0
    G.delta_location = (0, 0, 0); BO.delta_location = (0, 0, 0); sc.frame_set(0)
    if tx: tx.data.body = rot
def tick():
    if _tm.acao != "__defesa__":
        G.delta_location = (0, 0, 0); BO.delta_location = (0, 0, 0); return None
    _tm.n += 1
    if _tm.n >= _tm.total: trocar(); return 1.0 / 30.0
    G.delta_location = LADO * (_tm.v * _tm.n); sc.frame_set(_tm.n % _tm.N)
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0
trocar(); _tm.tick = tick; bpy.app.timers.register(tick, first_interval=0.1, persistent=True)
print("tocando defesa | deslize a", round(V * 30, 3), "m/s")
