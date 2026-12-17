# Organiza o APROVAR_segurar_pipas: uma pipa por vez na linha do tempo (61 quadros cada, sem intervalo), com marcador no nome da
# pipa; o avatar troca de pose na mesma faixa; a pipa fora da faixa dela fica escondida longe (empty sem ação = 50 m abaixo).
import bpy, json
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
ORDEM = globals()["ORDEM"]
ad = G.animation_data; ad.action = None; ad.use_nla = True
for t in list(ad.nla_tracks): ad.nla_tracks.remove(t)
tr = ad.nla_tracks.new(); tr.name = "SEGURAR_PIPAS"
for m in list(sc.timeline_markers): sc.timeline_markers.remove(m)
ini = 0; faixas = {}
for k, nome in enumerate(ORDEM):
    a = bpy.data.actions.get("segurar_pipa_" + nome)
    if a is None: continue
    st = tr.strips.new(nome, ini, a)
    st.extrapolation = 'HOLD' if k == 0 else 'HOLD_FORWARD'
    e = bpy.data.objects["PEGA_" + nome]; ea = e.animation_data; ea.action = None; ea.use_nla = True
    for t in list(ea.nla_tracks): ea.nla_tracks.remove(t)
    t = ea.nla_tracks.new(); s2 = t.strips.new(nome, ini, bpy.data.actions["segurar_pipa_" + nome + "_pipa"]); s2.extrapolation = 'NOTHING'
    e.location = Vector((0, 0, -50)); e.rotation_quaternion = (1, 0, 0, 0); e.scale = (1, 1, 1)
    sc.timeline_markers.new(nome, frame=ini)
    faixas[nome] = (ini, ini + 60); ini += 61
sc.frame_start = 0; sc.frame_end = ini - 1; sc.frame_set(30)
bpy.ops.wm.save_mainfile()
result = {"faixas": faixas, "fim": ini - 1}
