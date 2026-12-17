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
bpy.ops.wm.save_as_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/digo_novo_antes_dedos_2026-10-11.blend", copy=True)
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
        def lat_(v): return np.linalg.norm(v - dirm * (v @ dirm))
        if all(lat_(pos_no[a_] - pos_no[p_]) > 0.020 for p_ in pontas5): pontas5.append(a_)   # dedos separados de lado a lado
        if len(pontas5) == 5: break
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
    # região de cada dedo: nós com d > junção, ligados à ponta sem passar pela palma
    regiao = {}
    for tp in pontas5:
        lim = juncao[tp]; vis = {tp}; pilha = [tp]
        while pilha:
            a = pilha.pop()
            for b, c in viz[a]:
                if b not in vis and np.isfinite(d[b]) and d[b] > lim: vis.add(b); pilha.append(b)
        regiao[tp] = np.array(sorted(vis))
    # qual é o polegar: o de base mais perto do pulso (junção menor); o resto em ordem do lado do polegar ao mindinho
    base_pos = {tp: pos_no[regiao[tp]][np.argsort(d[regiao[tp]])[:30]].mean(0) for tp in pontas5}
    polegar = min(pontas5, key=lambda tp: juncao[tp])
    outros = [tp for tp in pontas5 if tp != polegar]
    lat = np.cross(dirm, np.array((0, 0, 1.0)))                                # na T: perpendicular ao dedo, no plano da palma
    pp = base_pos[polegar]
    outros.sort(key=lambda tp: base_pos[tp][1])                           # T: indicador na frente (−y), mindinho atrás
    ordem_d = [polegar] + outros
    info = {}
    for nome_d, tp in zip(DEDOS, ordem_d):
        reg = regiao[tp]; dz = d[reg]; lo, hi = juncao[tp], d[tp]
        nb = 10; bins = np.linspace(lo, hi, nb + 1); cents = []
        for i in range(nb):
            m = (dz >= bins[i]) & (dz <= bins[i + 1])
            if m.sum() > 3: cents.append(pos_no[reg[m]].mean(0))
        cents = np.array(cents)
        ponta = pos_no[tp]
        v0 = cents[min(2, len(cents) - 1)] - cents[0]; v0 /= np.linalg.norm(v0)
        visivel = np.linalg.norm(pos_no[tp] - cents[0])
        recuo = (0.60 if nome_d == "Thumb" else 0.42) * visivel                # MCP/CMC dentro da palma (a membrana fica no meio da 1ª falange)
        base = cents[0] - v0 * recuo
        comprimento = np.linalg.norm(ponta - base)
        # pontos das juntas ao longo da polilinha base→centróides→ponta
        poli = np.vstack([base, cents, ponta]); seg = np.linalg.norm(np.diff(poli, axis=0), axis=1); acc = np.concatenate([[0], np.cumsum(seg)])
        def em(f):
            s = f * acc[-1]; i = min(np.searchsorted(acc, s) - 1, len(seg) - 1); i = max(i, 0); u = (s - acc[i]) / max(seg[i], 1e-9)
            return poli[i] + (poli[i + 1] - poli[i]) * u
        fr = (0.0, 0.40, 0.68, 1.0) if nome_d == "Thumb" else (0.0, 0.45, 0.75, 1.0)
        juntas = [em(f) for f in fr]
        info[nome_d] = dict(juntas=juntas, reg=reg, poli=poli, acc=acc, comp=acc[-1])
        print(L, nome_d, "comprimento %.1f cm" % (100 * acc[-1]), "base", np.round(base, 3), "ponta", np.round(ponta, 3))
    RES[L] = dict(info=info, d=d, ok=ok, juncao=juncao)

# ---- ossos
for o in bpy.context.view_layer.objects: o.select_set(False)
R.hide_set(False); R.select_set(True); bpy.context.view_layer.objects.active = R
inv = mw.inverted()
with bpy.context.temp_override(window=win, area=area, active_object=R, object=R):
    bpy.ops.object.mode_set(mode='EDIT')
    eb = R.data.edit_bones
    for L, r in RES.items():
        mao = eb[f"{L}Hand"]
        for nome_d, inf in r["info"].items():
            J = inf["juntas"]; ant = mao
            for k in range(3):
                n = f"{L}Hand{nome_d}{k + 1}"
                b = eb.get(n) or eb.new(n)
                b.head = inv @ Vector(J[k]); b.tail = inv @ Vector(J[k + 1])
                b.parent = ant; b.use_connect = k > 0; b.use_deform = True
                b.align_roll(inv.to_3x3() @ Vector((0, 0, 1)))                # Z do osso para o dorso da mão (T: palma para baixo)
                ant = b
    bpy.ops.object.mode_set(mode='OBJECT')
for pb in R.pose.bones: pb.rotation_mode = 'QUATERNION'

# ---- pesos: ao longo da linha central de cada dedo
Wn = {}
def proj(p, poli, acc):
    best = (1e9, 0.0)
    for i in range(len(poli) - 1):
        a, b = poli[i], poli[i + 1]; ab = b - a; L2 = ab @ ab
        u = np.clip(((p - a) @ ab) / max(L2, 1e-12), -1.0 if i == 0 else 0.0, 1); q = a + np.outer(u, ab)   # antes da base: s negativo
        dist = np.linalg.norm(p - q, axis=1)
        if i == 0: best = (dist, acc[i] + u * np.sqrt(L2))
        else:
            m = dist < best[0]; best = (np.where(m, dist, best[0]), np.where(m, acc[i] + u * np.sqrt(L2), best[1]))
    return best
def ss(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
ITER_DEDOS = globals().get("ITER_DEDOS", 14); LARG_J = globals().get("LARG_J", 0.010)
for L, r in RES.items():
    gi = nomes.index(f"{L}Hand")
    idx_mao = np.nonzero(Wt[:, gi] > 0)[0]
    nos_m = np.unique(no[idx_mao]); P = pos_no[nos_m]                      # tudo por NÓ da superfície costurada
    melhor = np.full(len(nos_m), 1e9); dono = np.full(len(nos_m), -1); s_de = np.zeros(len(nos_m))
    lista = list(r["info"].items())
    for k, (nome_d, inf) in enumerate(lista):
        dist, s_ = proj(P, inf["poli"], inf["acc"])
        no_dedo = np.isin(nos_m, inf["reg"])
        perto = no_dedo | ((s_ > -0.015) & (s_ < 0.015) & (dist < 0.022)) | ((s_ >= 0.015) & (dist < 0.013))   # unhas (pedaços soltos) entram no dedo
        m = perto & (dist < melhor)
        melhor[m] = dist[m]; dono[m] = k; s_de[m] = s_[m]
    nb = len(lista) * 3; Wd = np.zeros((len(nos_m), nb + 1))               # colunas: 15 falanges + mão
    Wd[:, nb] = 1.0
    for k, (nome_d, inf) in enumerate(lista):
        m = dono == k
        if not m.any(): continue
        s_ = s_de[m]; comp = inf["comp"]
        j1 = (0.40 if nome_d == "Thumb" else 0.45) * comp; j2 = (0.68 if nome_d == "Thumb" else 0.75) * comp
        w_d = ss((s_ + 0.012) / 0.012)
        w2 = ss((s_ - (j1 - LARG_J / 2)) / LARG_J); w3 = ss((s_ - (j2 - LARG_J / 2)) / LARG_J)
        Wd[m, 3 * k] = w_d * (1 - w2); Wd[m, 3 * k + 1] = w_d * w2 * (1 - w3); Wd[m, 3 * k + 2] = w_d * w2 * w3; Wd[m, nb] = 1 - w_d
    # alisa pela superfície (só dentro da mão), para não ter degrau nas juntas
    idx_no = {n_: i for i, n_ in enumerate(nos_m)}
    e2 = no[ed]; e2 = e2[(e2[:, 0] != e2[:, 1])]
    dentro = np.zeros(nn, bool); dentro[nos_m] = True
    e2 = e2[dentro[e2[:, 0]] & dentro[e2[:, 1]]]; e2 = np.unique(np.sort(e2, 1), axis=0)
    mapa = np.full(nn, -1); mapa[nos_m] = np.arange(len(nos_m)); a_ = mapa[e2[:, 0]]; b_ = mapa[e2[:, 1]]
    grau = np.bincount(np.concatenate([a_, b_]), minlength=len(nos_m)).astype(float); grau[grau == 0] = 1
    for _ in range(ITER_DEDOS):
        sm = np.zeros_like(Wd); np.add.at(sm, a_, Wd[b_]); np.add.at(sm, b_, Wd[a_])
        Wd = 0.5 * Wd + 0.5 * sm / grau[:, None]
    Wd /= Wd.sum(1, keepdims=True)
    # pedaços soltos (unhas etc., sem aresta com a pele): copiam o peso do nó de pele mais perto
    rot = np.arange(len(nos_m)); 
    def raiz(x):
        while rot[x] != x: rot[x] = rot[rot[x]]; x = rot[x]
        return x
    for i_, j_ in zip(a_, b_):
        ri, rj = raiz(i_), raiz(j_)
        if ri != rj: rot[ri] = rj
    rz = np.array([raiz(i_) for i_ in range(len(nos_m))]); cont = np.bincount(rz, minlength=len(nos_m))
    principal = cont[rz] == cont.max(); soltos = np.nonzero(~principal)[0]
    if len(soltos):
        kd = KDTree(int(principal.sum())); ip = np.nonzero(principal)[0]
        for k_, i_ in enumerate(ip): kd.insert(P[i_], k_)
        kd.balance()
        for i_ in soltos: Wd[i_] = Wd[ip[kd.find(P[i_])[1]]]
    print(L, "nós em pedaços soltos (copiaram o peso da pele):", len(soltos))
    # vértices: peso da mão de cada vértice repartido conforme o seu nó
    lin = mapa[no[idx_mao]]; base_w = Wt[idx_mao, gi]
    for k, (nome_d, inf) in enumerate(lista):
        for j in range(3):
            Wn[f"{L}Hand{nome_d}{j + 1}"] = (idx_mao.tolist(), (base_w * Wd[lin, 3 * k + j]).tolist())
    Wt[idx_mao, gi] = base_w * Wd[lin, nb]
# grava
for n, (ids, ws) in Wn.items():
    g = M.vertex_groups.get(n) or M.vertex_groups.new(name=n)
    ids = np.array(ids); ws = np.round(np.array(ws), 3); okw = ws > 0.002
    g.remove(ids.tolist())
    for val in np.unique(ws[okw]): g.add(ids[okw][ws[okw] == val].tolist(), float(val), 'REPLACE')
for L in ("Left", "Right"):
    gi = nomes.index(f"{L}Hand"); g = M.vertex_groups[f"{L}Hand"]
    antes = np.array([v.index for v in me.vertices if any(x.group == gi for x in v.groups)])
    g.remove(antes.tolist())
    sel = np.nonzero(Wt[:, gi] > 0.002)[0]; ws = np.round(Wt[sel, gi], 3)
    for val in np.unique(ws): g.add(sel[ws == val].tolist(), float(val), 'REPLACE')
print("grupos de dedos:", len(Wn))
pior = 0.0
for (nome, f), c0 in ref.items():
    R.animation_data.action = bpy.data.actions[nome]; sc.frame_set(f); pior = max(pior, float(np.abs(coords() - c0).max()))
print("diferença máxima nas ações aprovadas (mm):", round(pior * 1000, 3))
R.animation_data.action = act0
for t in R.animation_data.nla_tracks: t.mute = False
