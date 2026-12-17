# Toca as manobras da BMX do lote em sequência, em laço, a 30 fps, com o nome no cabeçalho (como tools/animacao/aprovar).
# Corpo: bmx_<id>; bike: bmx_<id>_bike; guidão (se virar): bmx_<id>_guidao_<peça>. Não grava nada.
import bpy
from mathutils import Vector, Matrix
LOTE = globals().get("LOTE_G", ["manual", "nose_manual", "endo", "track_stand", "hop_180", "hop_360", "one_hander", "one_footer"])
def _ac(nome): return bpy.data.actions.get(nome + "_APROVADA") or bpy.data.actions.get(nome)
ACOES = [m for m in LOTE if _ac("bmx_" + m)]
TITULO = globals().get("TITULO_G", "MANOBRAS BMX")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]
PECAS = {o.name: o for o in BR.children}
FRENTE = [n for n in PECAS if n.startswith(("Bars", "Stem", "Forks", "Front", "Grip", "Silver")) or n in ("Peg.002", "Peg.003")]
G.animation_data_create(); BR.animation_data_create(); G.animation_data.use_nla = False
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
rv.view_location = BR.matrix_world.translation + Vector((0, 0, 0.6)); rv.view_distance = 3.6; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((-1.0, -0.6, 0.35)).normalized().to_track_quat('Z', 'Y')
ns = bpy.app.driver_namespace; ns["_man"] = ACOES; ns["_man_i"] = 0; ns["_man_p"] = 0


def _slot(ad, a):
    ad.action = a
    if a is not None and hasattr(ad, "action_slot") and a.slots: ad.action_slot = a.slots[0]


def _ir(i):
    m = ns["_man"][i]; a = _ac("bmx_" + m)
    _slot(G.animation_data, a); _slot(BR.animation_data, _ac("bmx_" + m + "_bike"))
    sc.frame_set(int(a.frame_range[0]))
    for n, o in PECAS.items():
        o.animation_data_create(); ga = _ac(f"bmx_{m}_peca_{n}") or _ac(f"bmx_{m}_guidao_{n}")
        _slot(o.animation_data, ga)
        if ga is None and ("loc_th0_" + n) in BR:                                    # pedivela nivelado, roda parada
            v = list(BR["loc_th0_" + n]); o.matrix_local = Matrix([v[k * 4:k * 4 + 4] for k in range(4)])
    a0, a1 = map(int, a.frame_range); sc.frame_start, sc.frame_end = a0, a1; sc.frame_set(a0)
    area.header_text_set(f"{TITULO} ({i + 1}/{len(ns['_man'])}): bmx_{m}  ·  {a1 - a0 + 1} quadros, {(a1 - a0 + 1) / 30:.2f} s")


def _passo():
    m = ns["_man"][ns["_man_i"]]; a = G.animation_data.action
    if a is None or a != _ac("bmx_" + m): _ir(ns["_man_i"]); return 1 / 30
    if sc.frame_current >= int(a.frame_range[1]):
        ns["_man_p"] += 1
        if ns["_man_p"] < 30: return 1 / 30
        ns["_man_p"] = 0; ns["_man_i"] = (ns["_man_i"] + 1) % len(ns["_man"]); _ir(ns["_man_i"])
    else:
        sc.frame_set(sc.frame_current + 1)
    for ar in w.screen.areas: ar.tag_redraw()
    return 1 / 30


if ACOES:
    _ir(0)
    if not bpy.app.timers.is_registered(_passo): bpy.app.timers.register(_passo, first_interval=0.5, persistent=True)
print("tocando:", ACOES)
