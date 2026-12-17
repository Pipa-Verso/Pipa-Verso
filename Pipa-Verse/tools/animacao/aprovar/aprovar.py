# 16/10/2026: Blender SÓ para o Eduardo aprovar (separado dos Blenders de trabalho dos agentes, que congelam enquanto geram).
# Abre a cópia APROVAR_2026-10-16.blend, puxa as ações pendentes de outros .blend e toca todas em sequência, em laço, a 30 fps,
# com o nome da animação no topo da janela. Não grava nada nos arquivos dos agentes.
import bpy, os
from mathutils import Vector
BL = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender"
# (ação, .blend de onde puxar se ainda não estiver aqui)
PENDENTES = [
    ("reacao_empurrao_costas", os.path.join(BL, "golpes_genies_reacao_golpe_2026-10-15.blend")),
]
for nome, origem in PENDENTES:
    if nome in bpy.data.actions or not origem: continue
    with bpy.data.libraries.load(origem, link=False) as (src, dst):
        if nome in src.actions: dst.actions = [nome]
ACOES = [n for n, _ in PENDENTES if n in bpy.data.actions]
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
if G.animation_data is None: G.animation_data_create()
ad = G.animation_data; ad.use_nla = False
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
rv.view_location = G.matrix_world.translation + Vector((0, 0.2, 0.5)); rv.view_distance = 4.2; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((-1.0, -0.9, 0.45)).normalized().to_track_quat('Z', 'Y')
ns = bpy.app.driver_namespace; ns["_apr"] = ACOES; ns["_apr_i"] = 0; ns["_apr_pausa"] = 0
def _ir(i):
    a = bpy.data.actions[ns["_apr"][i]]; ad.action = a
    if hasattr(ad, "action_slot") and a.slots: ad.action_slot = a.slots[0]
    a0, a1 = map(int, a.frame_range); sc.frame_start, sc.frame_end = a0, a1; sc.frame_set(a0)
    area.header_text_set(f"APROVAR ({i + 1}/{len(ns['_apr'])}): {a.name}  ·  {a1 - a0 + 1} quadros, {(a1 - a0 + 1) / 30:.2f} s")
def _passo():
    a = ad.action
    if a is None or a.name != ns["_apr"][ns["_apr_i"]]: _ir(ns["_apr_i"]); return 1 / 30
    if sc.frame_current >= int(a.frame_range[1]):
        ns["_apr_pausa"] += 1
        if ns["_apr_pausa"] < 30: return 1 / 30                # 1 s parado no fim de cada uma
        ns["_apr_pausa"] = 0; ns["_apr_i"] = (ns["_apr_i"] + 1) % len(ns["_apr"]); _ir(ns["_apr_i"])
    else:
        sc.frame_set(sc.frame_current + 1)
    for ar in w.screen.areas: ar.tag_redraw()
    return 1 / 30
if ACOES:
    _ir(0)
    if not bpy.app.timers.is_registered(_passo): bpy.app.timers.register(_passo, first_interval=0.5, persistent=True)
print("APROVAR tocando:", ACOES)
