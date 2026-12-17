# 17/10/2026 — Revisão (Eduardo: "só o avatar se move, o skate não faz nada"): toca em sequência o que já está feito, com o nome
# em cima. Nos grinds/slides o boneco e o skate DESLIZAM num corrimão (0,45 m) posto embaixo do ponto de apoio da manobra (trucks,
# truck de trás/da frente, meio do shape ou tail), como o Skate.cs faz no jogo; no manual o skate anda para a frente.
import bpy, sys, math
from mathutils import Vector, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]
M0 = Matrix(SK['SK_M0']); SK_C = Vector((-0.079, -0.023, 0.0))
RAIL_H = 0.45; VEL = 1.6   # m/s no trilho
APOIO = {"mn_5050": ("trucks", 0), "mn_5_0": ("tras", 0), "mn_nosegrind": ("frente", 0), "mn_salad": ("tras", 0), "mn_feeble": ("tras", 0),
         "mn_crooked": ("frente", 0), "mn_boardslide": ("meio", 1), "mn_lipslide": ("meio", 1), "mn_tailslide": ("tail", 1)}
ORDEM = [("xl_andar_APROVADA", "ANDAR (aprovado 15/10)"), ("xl_ollie_APROVADA", "OLLIE (aprovado 15/10)"),
         ("sk_trick_kickflip", "KICKFLIP"), ("mn_manual", "MANUAL"), ("mn_nose_manual", "NOSE MANUAL"),
         ("mn_5050", "50-50 GRIND"), ("mn_5_0", "5-0 GRIND"), ("mn_nosegrind", "NOSEGRIND"), ("mn_salad", "SMITH (salad do Skater XL)"),
         ("mn_feeble", "FEEBLE GRIND"), ("mn_crooked", "CROOKED GRIND"), ("mn_boardslide", "BOARDSLIDE"), ("mn_lipslide", "LIPSLIDE"),
         ("mn_tailslide", "TAILSLIDE")]
ORDEM += [(a.name, a.name.replace("sk_trick_", "").replace("_", " ").upper()) for a in bpy.data.actions
          if a.name.startswith("sk_trick_") and a.name != "sk_trick_kickflip" and not a.name.endswith("_skate")]
if bpy.data.actions.get("mn_casper"): ORDEM.append(("mn_casper", "CASPER"))
ORDEM = [x for x in ORDEM if bpy.data.actions.get(x[0]) and bpy.data.actions.get(x[0] + "_skate")]
for n in ("Bola", "Celular", "Lata"):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(True)
# raiz que leva boneco + skate pelo trilho
raiz = bpy.data.objects.get("_Demo_Raiz")
if raiz is None: raiz = bpy.data.objects.new("_Demo_Raiz", None); sc.collection.objects.link(raiz)
raiz.matrix_world = Matrix.Identity(4)
for o in (G, SK):
    if o.parent != raiz: mw = o.matrix_world.copy(); o.parent = raiz; o.matrix_parent_inverse = Matrix.Identity(4); o.matrix_world = mw
trilho = bpy.data.objects.get("_Demo_Trilho")
if trilho is None:
    me = bpy.data.meshes.new("_Demo_Trilho"); trilho = bpy.data.objects.new("_Demo_Trilho", me); sc.collection.objects.link(trilho)
    import bmesh; bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.025, radius2=0.025, depth=4.0); bm.to_mesh(me); bm.free()
    mat = bpy.data.materials.get("_Demo_Ferro") or bpy.data.materials.new("_Demo_Ferro"); mat.diffuse_color = (0.55, 0.57, 0.6, 1); mat.metallic = 0.9; mat.roughness = 0.3
    me.materials.append(mat)
tx = bpy.data.objects.get("_Nome_Anim")
if tx is None:
    cu = bpy.data.curves.new("_Nome_Anim", 'FONT'); tx = bpy.data.objects.new("_Nome_Anim", cu); sc.collection.objects.link(tx)
tx.hide_set(False); tx.data.size = 0.16; tx.data.align_x = 'CENTER'
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
_tm = sys.modules.setdefault("_skate_player", type(sys)("_skate_player"))
if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
_tm.acao = "__todas__"; _tm.i = -1; _tm.voltas = 0; _tm.t = 0.0; _tm.dir = None


def trocar():
    _tm.i = (_tm.i + 1) % len(ORDEM); nome, rot = ORDEM[_tm.i]
    raiz.matrix_world = Matrix.Identity(4)
    G.animation_data.action = bpy.data.actions[nome]; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
    sc.frame_start, sc.frame_end = 0, int(bpy.data.actions[nome].frame_range[1]); sc.frame_set(0); bpy.context.view_layer.update()
    _tm.voltas = 0; _tm.t = 0.0; _tm.dir = None; trilho.hide_set(True)
    T = SK.matrix_world @ M0.inverted(); R3 = T.to_3x3().normalized(); c = T @ SK_C
    F = R3 @ Vector((0, -1, 0)); F.z = 0; F.normalize(); L = F.cross(Vector((0, 0, 1))).normalized()
    if nome in APOIO:
        onde, atravessado = APOIO[nome]
        p = {"trucks": c, "tras": c - F * 0.22, "frente": c + F * 0.22, "meio": c, "tail": c - F * 0.36}[onde]
        alt = RAIL_H - (0.058 if onde in ("meio", "tail") else 0.035)
        d = L if atravessado else F
        _tm.dir = d; _tm.base = Vector((0, 0, alt))
        trilho.hide_set(False)
        trilho.matrix_world = Matrix.Translation(Vector((p.x, p.y, RAIL_H - 0.025))) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        raiz.matrix_world = Matrix.Translation(_tm.base - d * 1.5)
    elif nome in ("mn_manual", "mn_nose_manual", "xl_andar_APROVADA"):
        _tm.dir = F; _tm.base = Vector((0, 0, 0))
    hips = G.matrix_world @ G.pose.bones['Hips'].head
    tx.location = hips + Vector((0, 0, 1.15)); rv.view_location = Vector((c.x, c.y, 0.8)); rv.view_distance = 4.5
    tx.rotation_euler = rv.view_rotation.to_euler()
    tx.data.body = f"{_tm.i + 1}/{len(ORDEM)}  {rot}"


def tick():
    if _tm.acao != "__todas__": return None
    f = sc.frame_current + 1
    if f > sc.frame_end:
        _tm.voltas += 1
        if _tm.voltas >= 2: trocar(); return 1.0 / 30.0
        f = sc.frame_start
    if _tm.dir is not None:
        _tm.t += 1.0 / 30.0
        s = (_tm.t * VEL) % 3.0
        raiz.matrix_world = Matrix.Translation(_tm.base + _tm.dir * (s - 1.5))
        tx.location = (G.matrix_world @ G.pose.bones['Hips'].head) + Vector((0, 0, 1.15))
    sc.frame_set(f)
    for ar in w.screen.areas:
        if ar.type in ('VIEW_3D', 'DOPESHEET_EDITOR', 'TIMELINE'): ar.tag_redraw()
    return 1.0 / 30.0


sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'; rv.view_perspective = 'PERSP'
trocar(); _tm.tick = tick; bpy.app.timers.register(tick, first_interval=0.1, persistent=True)
bpy.ops.wm.save_mainfile()
print("revisão:", len(ORDEM), "animações:", [x[0] for x in ORDEM])
