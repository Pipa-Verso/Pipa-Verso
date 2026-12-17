# Ossos dos DEDOS do Digo novo (11/10), medidos na malha dele (Eduardo: mãos têm que fechar no carretel e na linha como o
# jogador). Por mão, na pose de repouso (T):
#  1. vértices da mão (grupo <L>Hand), grafo da superfície com as costuras soldadas;
#  2. distância geodésica a partir do pulso (Dijkstra pela superfície);
#  3. pontas = os 5 máximos; união crescente (do mais longe para o mais perto) diz em que profundidade cada dedo se junta à
#     palma (a "membrana") → região de cada dedo;
#  4. linha central do dedo = centróides por faixa de distância; junta da base (MCP) um pouco dentro da palma; falanges
#     0,45 / 0,30 / 0,25 do comprimento (polegar: base no pulso do polegar, CMC);
#  5. ossos <L>Hand{Thumb,Index,Middle,Ring,Pinky}{1,2,3} filhos da mão; pesos ao longo da linha central com transição de
#     6 mm nas juntas e 12 mm entre a palma e a 1ª falange.
# Nas ações que não mexem nos dedos a malha fica idêntica (os ossos novos seguem a mão).
import bpy, numpy as np, heapq, math
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; me = M.data; nv = len(me.vertices); sc = bpy.context.scene
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
(lambda **k: None)(filepath=r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/digo_novo_antes_dedos_2026-10-11.blend", copy=True)
DEDOS = ("Thumb", "Index", "Middle", "Ring", "Pinky")
mw = R.matrix_world
co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); W_ = np.array(M.matrix_world); co = co @ W_[:3, :3].T + W_[:3, 3]
nomes = [g.name for g in M.vertex_groups]
Wt = np.zeros((nv, len(nomes)), np.float32)
for v in me.vertices:
    for g in v.groups: Wt[v.index, g.group] = g.weight
for L0 in ("Left", "Right"):
    gi0 = nomes.index(f"{L0}Hand")
    for dd_ in DEDOS:
        for k_ in (1, 2, 3):
            n_ = f"{L0}Hand{dd_}{k_}"
            if n_ in nomes: Wt[:, gi0] += Wt[:, nomes.index(n_)]; Wt[:, nomes.index(n_)] = 0
ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
chv = np.round(co / 1e-5).astype(np.int64); _, no = np.unique(chv, axis=0, return_inverse=True); no = no.ravel(); nn = no.max() + 1
pos_no = np.zeros((nn, 3)); np.add.at(pos_no, no, co); pos_no /= np.bincount(no, minlength=nn)[:, None]

# referência: malha das ações aprovadas antes de mexer
def coords():
    ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh(); a = np.empty(nv * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
ACOES = ["digo_andar_APROVADA", "digo_acenar_APROVADA", "digo_comemorar_APROVADA", "digo_frustrado_APROVADA"]
for t in R.animation_data.nla_tracks: t.mute = True
act0 = R.animation_data.action; ref = {}
for nome in ACOES:
    R.animation_data.action = bpy.data.actions[nome]
    for f in (1, 13, 25): sc.frame_set(f); ref[(nome, f)] = coords()
R.animation_data.action = None
for pb in R.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()

RES = {}
for L, sx in (("Left", 1), ("Right", -1)):
    gi = nomes.index(f"{L}Hand")
    mv = Wt[:, gi] > 0.3
    nos = np.unique(no[mv]); dentro = np.zeros(nn, bool); dentro[nos] = True
    e = no[ed]; e = e[(e[:, 0] != e[:, 1]) & dentro[e[:, 0]] & dentro[e[:, 1]]]; e = np.unique(np.sort(e, 1), axis=0)
    viz = [[] for _ in range(nn)]
    comp = np.linalg.norm(pos_no[e[:, 0]] - pos_no[e[:, 1]], axis=1)
    for (a, b), c in zip(e, comp): viz[a].append((b, c)); viz[b].append((a, c))
    pulso = np.array(mw @ R.data.bones[f"{L}Hand"].head_local); dirm = np.array((mw @ R.data.bones[f"{L}Hand"].tail_local)) - pulso; dirm /= np.linalg.norm(dirm)
    ao_longo = (pos_no[nos] - pulso) @ dirm
    sementes = nos[ao_longo < np.percentile(ao_longo, 3)]
    d = np.full(nn, np.inf); hq = []
    for s in sementes: d[s] = 0.0; hq.append((0.0, s))
    heapq.heapify(hq)
    while hq:
        dd, a = heapq.heappop(hq)
        if dd > d[a]: continue
        for b, c in viz[a]:
            nd = dd + c
            if nd < d[b]: d[b] = nd; heapq.heappush(hq, (nd, b))
    ok = nos[np.isfinite(d[nos])]
    # máximos locais (nó sem vizinho mais longe) → 5 pontas mais longe do pulso, separadas 2,5 cm
    ordem = ok[np.argsort(-d[ok])]
    maximos = [a_ for a_ in ordem[:4000] if all(d[b_] <= d[a_] for b_, c_ in viz[a_])]
    pontas5 = []
    for a_ in maximos:
        if all(np.linalg.norm(pos_no[a_] - pos_no[p_]) > 0.025 for p_ in pontas5): pontas5.append(a_)
        if len(pontas5) == 5: break
    print(L, 'máximos', [(round(float(d[m_]), 3), tuple(np.round(pos_no[m_], 3))) for m_ in maximos[:14]])
    eh_ponta = set(pontas5)
    pai = {}; tip_de = {}; ativos = set(); juncao = {}
    def ach(x):
        while pai[x] != x: pai[x] = pai[pai[x]]; x = pai[x]
        return x
    for a in ordem:
        pai[a] = a; ativos.add(a); raizes = {ach(b) for b, c in viz[a] if b in ativos}
        tip_de[a] = [a] if a in eh_ponta else []
        if not raizes: continue
        raizes = list(raizes); grupos_t = [r for r in raizes if tip_de.get(r)] + ([a] if tip_de[a] else [])
        if len(grupos_t) >= 2:
            for r in grupos_t:
                for tp in tip_de[r]: juncao.setdefault(tp, d[a])
        nova = raizes[0]; jt = list(tip_de.get(nova, [])) + tip_de[a]
        for r in raizes[1:]: pai[r] = nova; jt += tip_de.get(r, []); tip_de.pop(r, None)
        pai[a] = nova; tip_de[nova] = jt
    print(L, 'pontas', [(tuple(np.round(pos_no[t_], 3)), round(float(d[t_]), 3), round(float(juncao.get(t_, -1)), 3)) for t_ in pontas5])
    pass
