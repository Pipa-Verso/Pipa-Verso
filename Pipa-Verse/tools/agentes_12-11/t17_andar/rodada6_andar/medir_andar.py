# t17 rodada6 (13/11/2026) — CONFERÊNCIA do andar_2m6 em TODOS os quadros (Lei do Eduardo, CLAUDE.md):
#  - deslize do pé no apoio: cada vértice do TÊNIS que encosta no chão (z < 2 mm) não pode andar no mundo enquanto encosta
#    (mundo = pose no lugar + 2,6 m/s × t, o mesmo que o jogo faz) → mm por apoio;
#  - pé × chão (z = 0 real): menor z da malha do tênis e do pé do corpo por quadro (apoio 0–1 mm; nunca < 0); folga no balanço;
#  - biomecânica (tools/animacao/biomecanica.py) todas as juntas; tornozelo = canela × pé; joelho;
#  - membros × corpo (tools/animacao/colisao.py) na malha: braços/pernas × tronco e × o outro membro (mm);
#  - malha: razão das arestas pose/repouso do corpo nas juntas (pernas, pés, braços, mãos);
#  - torção entre ossos vizinhos (≤ 36°); tremor (aceleração angular quadro a quadro, no laço); emenda do laço (N == 0).
import bpy, math, json
from mathutils import Vector
T = r"D:\Pipa Verse\Pipa-Verse\tools"
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; TEN = bpy.data.objects["Tenis_T2_M_unity"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "andar_2m6")
FWD = Vector((0, -1, 0))
W = G.matrix_world
P = G.pose.bones
def PH(b): return G.matrix_world @ G.pose.bones[b].head

def _pe_idx(o):
    grp = {g.index: g.name for g in o.vertex_groups}; out = {"Left": [], "Right": []}
    for v in o.data.vertices:
        if not v.groups: continue
        n = grp[max(v.groups, key=lambda x: x.weight).group]
        for l in out:
            if n.startswith(l) and ("Foot" in n or "ToeBase" in n or "LegTwist3" in n): out[l].append(v.index)
    return out

def _vs(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world
    vs = [M @ v.co for v in me.vertices]; ev.to_mesh_clear(); return vs

def medir(acao=ACAO, colis=True, passo_col=1):
    a = bpy.data.actions[acao]; q0 = int(a["q0"]); N = int(a["n"]); V = float(a["vel"]); fps = sc.render.fps
    E = bpy.data.objects.get("Esteira")
    if E: E.animation_data_clear(); E.location = (0, 0, 0)                 # mede no lugar + V·t (o que o jogo faz)
    # biomecânica (o conferidor quer o esqueleto no repouso)
    G.animation_data.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update()
    exec(open(T + r"\animacao\biomecanica.py", encoding="utf-8").read(), globals())
    bio = Biomecanica(G)
    # repouso da malha (distorção)
    grp = {g.index: g.name for g in CORPO.vertex_groups}
    reg = set()
    for v in CORPO.data.vertices:
        if v.groups:
            n = grp[max(v.groups, key=lambda x: x.weight).group]
            if any(k in n for k in ("UpLeg", "Leg", "Foot", "ToeBase", "Arm", "ForeArm", "Hand", "Hips", "Shoulder")): reg.add(v.index)
    ed = [e.vertices[:] for e in CORPO.data.edges if e.vertices[0] in reg and e.vertices[1] in reg]
    vr = _vs(CORPO); l0 = [(vr[i] - vr[j]).length for i, j in ed]
    G.animation_data.action = a
    if G.animation_data.action_slot is None and len(a.slots): G.animation_data.action_slot = a.slots[0]
    pior, fora = bio.conferir_acao(acao, 1, q0, q0 + N - 1)
    global colisoes, medir_todos
    exec(open(T + r"\animacao\colisao.py", encoding="utf-8").read(), globals())
    G.animation_data.action = a
    iT = _pe_idx(TEN); iC = _pe_idx(CORPO)
    contato = {"Left": {}, "Right": {}}; apoios = {"Left": [], "Right": []}; atual = {"Left": None, "Right": None}
    chao = []; col = {}; dist = (9, 0, None); tor = {}
    rots = []
    OSS = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"] + [l + b for l in ("Left", "Right") for b in ("UpLeg", "Leg", "Foot", "ToeBase", "Arm", "ForeArm", "Hand")]
    def torc(a_, b_):
        ra = G.data.bones[a_].matrix_local.to_3x3().normalized(); rb = G.data.bones[b_].matrix_local.to_3x3().normalized()
        wa = (W @ P[a_].matrix).to_3x3().normalized(); wb = (W @ P[b_].matrix).to_3x3().normalized()
        q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
        t = math.degrees(2 * math.atan2(q.y, q.w)); return abs((t + 180) % 360 - 180)
    PARES = [(l + x, l + y) for l in ("Left", "Right") for x, y in (("UpLeg", "Leg"), ("Leg", "Foot"), ("Arm", "ForeArm"), ("ForeArm", "Hand"),
             ("ForeArmTwist3Bind", "Hand"), ("ForeArmTwist1Bind", "ForeArmTwist2Bind"), ("LegTwist3Bind", "Foot"))]
    PARES = [p for p in PARES if p[0] in P and p[1] in P]
    for k in range(N + 1):
        f = q0 + k; sc.frame_set(f); bpy.context.view_layer.update()
        desl = FWD * V * (k / fps)
        rots.append({b: (W @ P[b].matrix).to_quaternion() for b in OSS})
        if k == N: break
        vt = _vs(TEN); vc = _vs(CORPO)
        lin = {"q": k}
        for l in ("Left", "Right"):
            zt = min(vt[i].z for i in iT[l]); zc = min(vc[i].z for i in iC[l]); lin[l] = (round(zt * 1000, 2), round(zc * 1000, 2))
            em = set()
            for i in iT[l]:
                v = vt[i]
                if v.z < 0.002:
                    w = v + desl; em.add(i)
                    if i not in contato[l]: contato[l][i] = w.copy()
                    else:
                        d = (Vector((w.x, w.y, 0)) - Vector((contato[l][i].x, contato[l][i].y, 0))).length
                        if atual[l] is not None: atual[l]["desl_mm"] = max(atual[l]["desl_mm"], d * 1000)
            for i in list(contato[l]):
                if i not in em: del contato[l][i]
            if em and atual[l] is None: atual[l] = {"ini": k, "fim": k, "desl_mm": 0.0}; apoios[l].append(atual[l])
            elif em: atual[l]["fim"] = k
            elif atual[l] is not None: atual[l] = None
        chao.append(lin)
        if colis and k % passo_col == 0:
            for mb, r in medir_todos().items():
                for alvo, (pen, nrm, n, fundo) in r.items():
                    kk = mb + "×" + alvo; col[kk] = max(col.get(kk, 0.0), pen * 1000)
        mx, mn = 0, 9
        for (i, j), L0 in zip(ed, l0):
            if L0 > 1e-5:
                r_ = (vc[i] - vc[j]).length / L0; mx = max(mx, r_); mn = min(mn, r_)
        if mx > dist[1] or mn < dist[0]: dist = (min(mn, dist[0]), max(mx, dist[1]), k)
        for a_, b_ in PARES:
            t = torc(a_, b_); kk = a_ + ">" + b_
            if t > tor.get(kk, (0, 0))[0]: tor[kk] = (round(t, 1), k)
    # laço: quadro N igual ao 0
    ang = lambda q1, q2: min(math.degrees(q1.rotation_difference(q2).angle), 360 - math.degrees(q1.rotation_difference(q2).angle))
    emenda = max(ang(rots[0][b], rots[N][b]) for b in OSS)
    vel = {b: [ang(rots[i][b], rots[i + 1][b]) for i in range(N)] for b in OSS}
    trem = sorted(((max(abs(v[(i + 1) % N] - v[i]) for i in range(N)), b, max(v)) for b, v in vel.items()), reverse=True)[:5]
    # apoios que cruzam o laço (começam no fim e continuam no início): junta o último com o primeiro
    for l in apoios:
        ap = apoios[l]
        if len(ap) > 1 and ap[0]["ini"] == 0 and ap[-1]["fim"] == N - 1:
            ap[0]["desl_mm"] = max(ap[0]["desl_mm"], ap[-1]["desl_mm"]); ap[0]["ini"] = ap[-1]["ini"] - N; ap.pop()
    apoio_q = {l: [k for k, c in enumerate(chao) if c[l][0] < 2.0] for l in ("Left", "Right")}
    bal_q = {l: [k for k in range(N) if k not in apoio_q[l]] for l in apoio_q}
    res = dict(acao=acao, quadros=N, fps=fps, vel=V, passada_m=round(float(a["passada_m"]), 4), passo_m=round(float(a["passada_m"]) / 2, 4),
               cadencia=round(2 * fps / N, 3),
               deslize_por_apoio_mm={l: [(c["ini"], c["fim"], round(c["desl_mm"], 2)) for c in apoios[l]] for l in apoios},
               pe_chao_apoio_mm={l: (round(min(chao[k][l][0] for k in apoio_q[l]), 2) if apoio_q[l] else None,
                                     round(max(min(chao[k][l][0], 99) for k in apoio_q[l]), 2) if apoio_q[l] else None) for l in apoio_q},
               chao_min_tenis_mm=round(min(min(c["Left"][0], c["Right"][0]) for c in chao), 2),
               chao_min_corpo_mm=round(min(min(c["Left"][1], c["Right"][1]) for c in chao), 2),
               folga_balanco_min_mm={l: round(min((chao[k][l][0] for k in bal_q[l] if 0.25 < ((k / N - (0 if l == "Left" else 0.5)) % 1 - 0.6) / 0.4 < 0.85), default=-1), 1) for l in bal_q},
               bio=Biomecanica.resumo(pior, fora), bio_pior={k: v for k, v in pior.items() if any(s in k for s in ("tornozelo", "joelho", "quadril", "cotovelo", "ombro", "coluna", "pescoco", "punho"))},
               colisao_mm={k: round(v, 2) for k, v in col.items()}, malha_arestas=dict(min=round(dist[0], 3), max=round(dist[1], 3), q=dist[2]),
               torcao_max={k: v for k, v in sorted(tor.items(), key=lambda x: -x[1][0])[:6]}, emenda_laco_graus=round(emenda, 4),
               tremor=[(round(x, 2), b, round(v, 2)) for x, b, v in trem], chao_por_quadro=chao)
    json.dump(res, open(T + r"\agentes_12-11\t17_andar\rodada6_andar\medicao.json", "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    sc.frame_set(q0)
    r2 = dict(res); r2.pop("chao_por_quadro"); return r2
