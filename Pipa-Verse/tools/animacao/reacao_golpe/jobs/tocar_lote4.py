ACOES=["maos_ao_alto","abaixar","susto","sacudir_punho","filmar","desvio_lateral","andar_apressado","andar_com_medo"]
# Toca em laço, uma atrás da outra, as ações do lote (ACOES), com o NOME DA AÇÃO no cabeçalho do viewport.
import bpy
from mathutils import Vector
ACOES = [a for a in globals().get("ACOES", ()) if a in bpy.data.actions]
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False
ns = bpy.app.driver_namespace; ns["_toca_gta4"] = False
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
rv.view_location = G.matrix_world.translation + Vector((0, 0.2, 0.5)); rv.view_distance = 4.2; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((-1.0, -0.9, 0.45)).normalized().to_track_quat('Z', 'Y')
ns["_pend"] = ACOES; ns["_pend_i"] = 0; ns["_pend_pausa"] = 0
def _ir(i):
    a = bpy.data.actions[ns["_pend"][i]]; ad.action = a
    cel = bpy.data.objects.get("Celular_filmar")
    if cel:
        filmando = a.name == "filmar"
        cel.hide_viewport = not filmando; cel.hide_set(not filmando)
        if filmando and bpy.data.actions.get("filmar_celular"):
            if not cel.animation_data: cel.animation_data_create()
            cel.animation_data.action = bpy.data.actions["filmar_celular"]; cel.animation_data.action_slot = bpy.data.actions["filmar_celular"].slots[0]
    a0, a1 = map(int, a.frame_range); sc.frame_start, sc.frame_end = a0, a1; sc.frame_set(a0)
    try: area.header_text_set("LOTE 4 (%d/%d) — %s   |   %d quadros, %.2f s" % (i + 1, len(ns["_pend"]), a.name, a1 - a0 + 1, (a1 - a0 + 1) / sc.render.fps))
    except Exception: pass
def _passo():
    if not ns.get("_pend"):
        try: area.header_text_set(None)
        except Exception: pass
        return None
    a = ad.action
    if a is None or a.name != ns["_pend"][ns["_pend_i"]]: _ir(ns["_pend_i"]); return 1 / 30
    a1 = int(a.frame_range[1])
    if sc.frame_current >= a1:
        ns["_pend_pausa"] += 1
        if ns["_pend_pausa"] < 15: return 1 / 30
        ns["_pend_pausa"] = 0; ns["_pend_i"] = (ns["_pend_i"] + 1) % len(ns["_pend"]); _ir(ns["_pend_i"])
    else:
        sc.frame_set(sc.frame_current + 1)
    for ar in w.screen.areas: ar.tag_redraw()
    return 1 / 30
if ACOES:
    _ir(0)
    if not bpy.app.timers.is_registered(_passo): bpy.app.timers.register(_passo, first_interval=0.1, persistent=True)
print("tocando em sequência (nome no cabeçalho):", ACOES)
