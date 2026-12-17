# Verificador do motorista (06/10/2026): mede pela MALHA do corpo (avatar Genies "Default", com a pose avaliada)
#  - vértices do corpo DENTRO de peças do carro (raio para cima: número ímpar de cruzamentos com a mesma peça = dentro)
#  - glúteo/coxa x assento (folga mínima), costas x encosto, solas x pedal/assoalho, mãos dentro do aro
# em vários quadros do laço. Não mexe em nada.
import bpy, math, json
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Fusca")
C = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))[CARRO]
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]; sc = bpy.context.scene
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
def grupo(v): return _GR[max(v.groups, key=lambda x: x.weight).group] if v.groups else ""
REGIOES = {"pe": ("Foot", "Toe"), "mao": ("Hand",), "perna": ("UpLeg", "Leg"), "tronco": ("Hips", "Spine"), "braco": ("Arm",), "cabeca": ("Head", "Neck")}
reg = {}
for v in CORPO.data.vertices:
    gn = grupo(v)
    for r, ks in REGIOES.items():
        if any(k in gn for k in ks): reg[v.index] = r; break
dg = bpy.context.evaluated_depsgraph_get()
pecas = {}
for o in col.all_objects:
    if o.type != 'MESH' or not o.data.polygons or "_Roda_" in o.name or o.name.endswith("_LOD1"): continue
    if o.name in C.get("fora_do_teste", []): continue                 # ex.: chassi por baixo do assoalho (normal para baixo)
    pecas[o.name] = (BVHTree.FromObject(o, dg), o.matrix_world.inverted(), o.matrix_world.copy())   # árvore no espaço LOCAL
def dentro(tt, p):
    t, inv, M = tt; p = inv @ p; up = (inv.to_3x3() @ Vector((0, 0, 1))).normalized()
    n = 0; o = p.copy()
    for _ in range(30):
        h = t.ray_cast(o, up, 5.0)
        if h[0] is None: break
        n += 1; o = h[0] + up * 1e-4
    return n % 2 == 1
_N = [t for t in G.animation_data.nla_tracks]
for t in _N: t.mute = True
G.animation_data.action = bpy.data.actions[f'dirigir_{CARRO.lower()}']  # acao_verif
res = {}; ONDE = {}
for q in (0, 15, 33, 45):
    sc.frame_set(q); dg = bpy.context.evaluated_depsgraph_get()
    me = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
    pts = [(i, M @ v.co) for i, v in enumerate(me.vertices) if i in reg]
    CORPO.evaluated_get(dg).to_mesh_clear()
    QUADRIL = G.matrix_world @ G.pose.bones["Hips"].head + Vector((0, 0, 0.15))
    inv = {}
    for nome, t in pecas.items():
        for i, p in pts[::3]:
            # só testa perto da peça (ponto mais próximo a < 10 cm)
            # as peças do carro são cascas abertas (paridade não serve): penetração = ponto ATRÁS da face mais próxima
            # (lado oposto à normal, que aponta para o lado visível) e a menos de 3 cm dela
            if reg[i] == "mao" and nome == C["volante"]: continue      # mão x aro: medido à parte (dedos envolvem o aro)
            lp = t[1] @ p; ph = t[0].find_nearest(lp, 0.03)
            if ph[0] is None: continue
            # lado da face onde está o corpo: o do quadril (normais do carro nem sempre apontam para dentro da cabine)
            lado_corpo = (t[1] @ QUADRIL - ph[0]).dot(ph[1])
            if (lp - ph[0]).dot(ph[1]) * (1 if lado_corpo >= 0 else -1) < -0.002:
                k = (nome[:22], reg[i] + ('E' if (p - O).x > C['quadril'][0] else 'D')); prof = ph[3]
                if prof > inv.get(k, 0): ONDE[k] = tuple(round(x, 3) for x in p - O)
                inv[k] = max(inv.get(k, 0), prof)
    res[q] = {f"{a}|{b}": round(v * 100, 1) for (a, b), v in sorted(inv.items(), key=lambda kv: -kv[1])[:10]}
    print("quadro", q, "corpo atrás de face do carro a < 3 cm (cm, máx por peça/região):", res[q] or "nenhum", {f"{a}|{b}": ONDE[(a, b)] for (a, b) in inv} if q == 0 else "")
# folgas: sola mais baixa x o que está embaixo; glúteo x assento
sc.frame_set(0); dg = bpy.context.evaluated_depsgraph_get()
me = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
P = {i: M @ v.co for i, v in enumerate(me.vertices) if i in reg}
CORPO.evaluated_get(dg).to_mesh_clear()
def mais_perto(regiao, filtro=lambda p: True):
    m = (9, None, None)
    for i, p in P.items():
        if reg[i] != regiao or not filtro(p): continue
        for nome, t in pecas.items():
            h = t[0].find_nearest(t[1] @ p, 0.2)
            if h[0] is not None:
                d = ((t[2] @ h[0]) - p).length
                if d < m[0]: m = (d, nome[:20], tuple(round(x, 3) for x in p - O))
    return m
lado_d = lambda p: (p - O).x < C["quadril"][0] - 0.0
lado_e = lambda p: (p - O).x >= C["quadril"][0] - 0.0
print("pé direito: peça mais perto %.1f cm (%s) em %s" % ((mais_perto("pe", lambda p: (p - O).x < 0.27)[0]) * 100, *mais_perto("pe", lambda p: (p - O).x < 0.27)[1:]))
print("pé esquerdo: peça mais perto %.1f cm (%s) em %s" % ((mais_perto("pe", lambda p: (p - O).x >= 0.27)[0]) * 100, *mais_perto("pe", lambda p: (p - O).x >= 0.27)[1:]))
print("tronco/quadril: peça mais perto %.1f cm (%s) em %s" % ((mais_perto("tronco")[0]) * 100, *mais_perto("tronco")[1:]))
print("coxas: peça mais perto %.1f cm (%s) em %s" % ((mais_perto("perna", lambda p: (p - O).z > 0.4)[0]) * 100, *mais_perto("perna", lambda p: (p - O).z > 0.4)[1:]))

for t in _N: t.mute = False
G.animation_data.action = None
