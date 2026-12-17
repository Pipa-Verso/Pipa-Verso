# t17 rodada17 — deixa o clipes_chao_APROVAR_2026-11-16.blend pronto para o Eduardo: tira as armaduras de referência importadas dos FBX,
# grava o arquivo e toca as 7 ações *_CHAO1611 em sequência, em laço, a 30/s, com o nome no topo da janela (1 s parado no fim de cada).
# Para comparar com o de antes: trocar a ação do "Genies" para <clipe>_ANTES (ficam no arquivo, com usuário falso).
import bpy
from mathutils import Vector
sc = bpy.context.scene; sc.render.fps = 30
G = bpy.data.objects['Genies']
col = bpy.data.collections.get('FBX_originais')
if col:
    for o in list(col.objects):
        d = o.data; bpy.data.objects.remove(o, do_unlink=True)
        if d and d.users == 0: bpy.data.armatures.remove(d)
    bpy.data.collections.remove(col)
for a in list(bpy.data.actions):
    if a.name.startswith('FBX_'): bpy.data.actions.remove(a)
cam = bpy.data.objects.get('Cam_foto')
if cam: bpy.data.objects.remove(cam, do_unlink=True)
bpy.data.objects['Chao_xadrez'].hide_set(False)
ORDEM = ['reacao_cambalear', 'reacao_cair', 'reacao_levantar', 'pegar_chao', 'cadeira_sentar', 'cadeira_sentado', 'cadeira_levantar']
ACOES = [n + '_CHAO1611' for n in ORDEM if (n + '_CHAO1611') in bpy.data.actions]
ad = G.animation_data; ad.use_nla = False
ad.action = bpy.data.actions[ACOES[0]]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.shading.type = 'SOLID'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
rv.view_perspective = 'PERSP'; rv.view_location = Vector((0.0, 0.1, 0.45)); rv.view_distance = 3.4
rv.view_rotation = Vector((1.0, -0.55, 0.32)).normalized().to_track_quat('Z', 'Y')
bpy.ops.wm.save_mainfile()
ns = bpy.app.driver_namespace; ns["_t17"] = ACOES; ns["_t17_i"] = 0; ns["_t17_p"] = 0
def _ir(i):
    a = bpy.data.actions[ns["_t17"][i]]; ad.action = a
    if hasattr(ad, "action_slot") and a.slots: ad.action_slot = a.slots[0]
    a0, a1 = map(int, a.frame_range); sc.frame_start, sc.frame_end = a0, a1; sc.frame_set(a0)
    area.header_text_set(f"APROVAR t17 ({i + 1}/{len(ns['_t17'])}): {a.name}  ·  {a1 - a0 + 1} quadros, {(a1 - a0 + 1) / 30:.2f} s  ·  antes = {a.name.replace('_CHAO1611', '_ANTES')}")
def _passo():
    a = ad.action
    if a is None or a.name not in ns["_t17"]: return 0.5               # alguém trocou a ação à mão: não atrapalha
    if a.name != ns["_t17"][ns["_t17_i"]]: ns["_t17_i"] = ns["_t17"].index(a.name)
    if sc.frame_current >= int(a.frame_range[1]):
        ns["_t17_p"] += 1
        if ns["_t17_p"] < 30: return 1 / 30
        ns["_t17_p"] = 0; ns["_t17_i"] = (ns["_t17_i"] + 1) % len(ns["_t17"]); _ir(ns["_t17_i"])
    else:
        sc.frame_set(sc.frame_current + 1)
    for ar in w.screen.areas: ar.tag_redraw()
    return 1 / 30
_ir(0)
if not bpy.app.timers.is_registered(_passo): bpy.app.timers.register(_passo, first_interval=0.5, persistent=True)
result = {'tocando': ACOES, 'arquivo': bpy.data.filepath, 'acoes_no_arquivo': sorted(a.name for a in bpy.data.actions)}
