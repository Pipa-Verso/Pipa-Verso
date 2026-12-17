# T01 — busca do lugar/agachamento + geração da ação "pegar_foto_chao" (rodar pela fila do Blender do T01)
import json, math
T01 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T01_foto_chao"
# BB 05/11/2026: cópia de v5/gerar5.py para a pega NOVA (canto INFERIOR direito, a mão sobe e termina na segurar_foto_cima)
BB = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco"
exec(open(BB + "/hold_lib.py", encoding="utf-8").read())
V5 = T01 + "/v5"
exec(open(BB + "/cima_lib.py", encoding="utf-8").read())
exec(open(BB + "/pegar_cima_ajustes.py", encoding="utf-8").read())
ETAPA = globals().get("ETAPA", "busca")
PRM_ARQ = BB + "/prm_pegar.json"
def mao_relaxada(l):
    sh = P(l + "Arm"); return sh - U * 0.49 + fora_de(l) * 0.10 + F * 0.06
# 29/10: torção do antebraço repartida nos ossos Twist (¼ ½ ¾), nunca girando o osso ForeArm inteiro (a pele do cotovelo torcia)
TWB = [f"{l}ForeArmTwist{k}Bind" for l in ("Left", "Right") for k in (1, 2, 3)]
def repartir_torcao(l):
    for k in (1, 2, 3):
        b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
        if b: b.matrix_basis.identity()
    upd()
    Rf = Wm(l + "ForeArm").to_3x3().normalized(); Rh = Wm(l + "Hand").to_3x3().normalized()
    q = (Rf.inverted() @ Rh).to_quaternion(); tw = 2 * math.atan2(q.y, q.w)
    if tw > math.pi: tw -= 2 * math.pi
    if tw < -math.pi: tw += 2 * math.pi
    eixo = (P(l + "Hand") - P(l + "ForeArm")).normalized(); Mh = Wm(l + "Hand")
    for k, f in ((1, 0.25), (2, 0.5), (3, 0.75)):
        b = f"{l}ForeArmTwist{k}Bind"
        if b in G.pose.bones: rotW(b, Quaternion(eixo, tw * f))
    setW(l + "Hand", Mh)
    return math.degrees(tw)
TORCAO = {}
def por_mao(l, alvo_pos, R):
    sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * FORA_COT.get(l, 0.25) - F * 0.05 + F * TRAS_COT.get(l, 0.0)
    for k in (1, 2, 3):
        b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
        if b: b.matrix_basis.identity()
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo_pos, polo)
    Mh2 = Wm(l + "Hand"); Rn = R.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    TORCAO[l] = repartir_torcao(l)
    return (P(l + "Hand") - alvo_pos).length

PRM = json.load(open(PRM_ARQ)) if os.path.exists(PRM_ARQ) else dict(d=0.40, e=0.12, psi=0.0, DH=0.15, HB=0.12, TP=70.0, TS=14.0, JOE=0.06, beta=45.0, SH=15.0)
VERT_MAO = [i for i, d in enumerate(DONO) if d.startswith(M_ + "Hand")]
VERT_IDX = [i for i, d in enumerate(DONO) if d.startswith(M_ + "HandIndex")]

def lug_de(p): return lugar(p["d"], p["e"], p["psi"])
def body(p): return (p["DH"], p["HB"], p["TP"], p["TS"], p["JOE"], p.get("JOE_E", p["JOE"]))
def ombro(p, s):
    """escápula: o ombro direito vai para a frente e para baixo (protração ~SH°) para alcançar o chão"""
    lat = p.get("LAT", 0.0) * s
    if lat > 0:   # tronco inclina para o lado da mão que pega (o ombro direito desce), dividido nas 3 vértebras
        for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(F, math.radians(lat / 3.0)))
    a = p.get("SH", 0) * s
    if a > 0:   # protração (ombro para a frente, em volta do vertical) + depressão (para baixo, em volta da frente), 2:1
        rotW(M_ + "Shoulder", Quaternion(U, math.radians(a))); rotW(M_ + "Shoulder", Quaternion(F, math.radians(a * 0.5)))
def mao_esq(s):
    """29/10: mão esquerda solta; agachando, apoia em cima do joelho, por fora (contato MEDIDO na malha do adulto: a pele da mão
    fica a 1–3 mm da coxa/canela e nunca entra na coxa, na barriga ou na outra perna). Aproximação por bisseção numa direção fixa."""
    sh = P("LeftArm"); a = mao_relaxada("Left"); wk = ss((s - 0.05) / 0.45)
    kn = P("LeftLeg"); coxa = (P("LeftLeg") - P("LeftUpLeg")).normalized(); fo = fora_de("Left")
    base = kn - coxa * 0.08 + fo * 0.05 + U * 0.10
    alvo0 = a.lerp(base, wk) if wk > 0 else a
    polo = sh - U * 0.25 - F * 0.3 + fo * 0.2
    dv = (-(U * 0.75) - fo * 0.66).normalized()          # da posição de cima/de fora em direção ao joelho
    MAO_E = {"Left_mao", "Left_dedo", "Left_antebraco"}; ALV = {"Left_coxa", "Left_canela", "tronco", "Right_coxa", "Right_canela"}
    def em(t):
        ik2("LeftArm", "LeftForeArm", "LeftHand", alvo0 + dv * t, polo); dedos("Left", 0.0)
        pts_, tris_ = _avaliar(); return dist_regiao(pts_, tris_, MAO_E, ALV)
    if not globals().get("APOIO_MALHA", True): em(0.0); return alvo0
    d0 = em(0.0)
    if d0 >= 0.0008 and (wk < 0.98 or d0 <= 0.004): return alvo0
    lo, hi = -0.15, 0.12                                   # lo: longe (folga grande); hi: dentro
    if d0 < 0.0008: hi = 0.0
    else: lo = 0.0
    for _ in range(12):
        m = (lo + hi) / 2; d = em(m)
        if d > 0.002: lo = m
        else: hi = m
    em(lo); return alvo0 + dv * lo

def mao_pega(lug, beta):
    Mfl = foto_chao(lug, beta); Hg = Mfl @ REL.inverted()
    return Mfl, Hg.translation.copy(), Hg.to_3x3().normalized()

def pose_pega(p, s=1.0):
    lug = lug_de(p); Mfl, hp, hr = mao_pega(lug, p["beta"])
    canto = Mfl @ PIN
    corpo(s, canto, 1.0, 0, body(p)); ombro(p, s)
    err = por_mao(M_, hp, hr); dedos(M_, 2.0)
    mao_esq(s)
    return lug, Mfl, err

# 29/10: margem de segurança dentro da lei (nada "no limite"): quadril ≤ 118°, coluna ≤ 55°, punho ≤ 70°/25°, tornozelo ≤ 17°
MARGEM = {"Right_quadril_flex": 118, "Left_quadril_flex": 118, "coluna_flex": 55, "Right_punho": 70, "Right_punho_lat": 25,
          "Left_punho": 70, "Left_punho_lat": 25, "Right_tornozelo": 30, "Left_tornozelo": 30, "pescoco_flex": 45}
def avaliar(p, detalhe=False):
    p = dict(p); p["dz0"] = 0.0; K = chaves(p); lug, Mfl, err0 = pose_pega(p)
    VM = [i for i, d in enumerate(DONO) if d.startswith(M_ + "Hand")]
    for _ in range(2):
        por_mao(M_, K["G0"], K["R1"]); pz = malha_mundo(); zm = min(pz[i].z for i in VM) - O.z
        p["dz0"] = p["dz0"] + (0.0018 - zm); K = chaves(p); lug, Mfl, err0 = pose_pega(p)
    err_t = por_mao(M_, K["G0"], K["R1"]); err_pg = por_mao(M_, K["PG"], K["R1"])
    lug, Mfl, err = pose_pega(p); err = err + err_t + err_pg
    fora, m = nota_bio()
    tw, dob = pulso(M_)
    tw = abs(TORCAO.get(M_, 0.0))                     # BB: torção real do antebraço (a que vai para os ossos Twist)
    pts, tris_ = _avaliar()
    col = colisoes(lug, pts)
    cc = colisao_corpo(pts, tris_)
    # mão: o mais baixo da pele não entra no chão
    zmin = min(pts[i].z for i in VERT_MAO) - O.z
    n = err * 300 + sum(10.0 + max(0.0, lim[0] - v, v - lim[1]) * 0.2 for k, v, lim in fora) \
        + sum(col.values()) * 0.05 + max(0.0, dob - 50) * 0.02 + max(0.0, tw - 15) * 0.02 + max(0.0, -zmin) * 200 \
        + p["DH"] * 0.3 + abs(p["psi"]) * 0.002 + max(0.0, 20 - m["Right_cotovelo_flex"]) * 0.01         + sum(v[1] for v in cc.values()) * 0.08 + sum(max(0.0, -v[0]) for v in cc.values()) * 0.05         + sum(max(0.0, abs(m[k]) - lim) * 3.0 for k, lim in MARGEM.items()) + sum(col.values()) * 1.0         + max(0.0, tw - 40) * 0.2
    if detalhe:
        return n, dict(corpo={k: v for k, v in cc.items() if v[1] or v[0] < 2}, err_mm=round(err * 1000, 1), pulso=(round(tw), round(dob)), col=col, fora=fora, zmin_mm=round(zmin * 1000, 1),
                       joelhos=(round(m["Right_joelho_flex"]), round(m["Left_joelho_flex"])), quadril=(round(m["Right_quadril_flex"]), round(m["Left_quadril_flex"])),
                       coluna=round(m["coluna_flex"]), tornozelo=(round(m["Right_tornozelo"]), round(m["Left_tornozelo"])), cotovelo=round(m["Right_cotovelo_flex"]))
    return n

# ================================================================== geração da ação
F_DESCE, F_TOQUE, F_PEGA, F_FIM, N_TOT = 30, 38, 46, 80, 84
NOME = "pegar_foto_chao"
def cl(x): return max(0.0, min(1.0, x))

def s_de(f):
    if f <= F_DESCE: return ss(f / F_DESCE)
    if f <= F_PEGA: return 1.0
    return 1.0 - ss((f - F_PEGA) / (F_FIM - F_PEGA))

def chaves(p):
    lug = lug_de(p); b = p["beta"]
    M0 = foto_chao(lug, 0.0); H0 = M0 @ REL.inverted()
    M1 = foto_chao(lug, b);   H1 = M1 @ REL.inverted()
    Tb = dir2b(TOPO, lug)                                       # do jogador para longe (topo da imagem)
    hc = (M1 @ PIN).z - O.z                                     # altura do canto pego quando a pinça fecha
    recuo = (H / 2 - PIN.y) * (1 - math.cos(math.radians(b)))   # BB: gira em volta da borda de CIMA
    # toque: mesma mão, a ponta do indicador no chão logo além da borda de cima (a unha entra por baixo dela)
    G0 = H1.translation - U * hc + Tb * (recuo + p.get("desliza", 0.012)) + U * p.get("dz0", 0.0)
    PG = G0 + U * p.get("pg_u", 0.06) - Tb * p.get("pg_t", 0.0)
    R1 = H1.to_3x3().normalized()
    corpo(1.0, None, 0.0, 0, body(p)); ombro(p, 1.0); sh1 = P(M_ + "Arm")
    corpo(0.0, None, 0.0, 0, body(p)); sh0 = P(M_ + "Arm"); r0 = mao_relaxada(M_) - sh0
    return dict(lug=lug, Tb=-Tb, M1=M1, R0=R1, R1=R1, G0=G0, G1=H1.translation.copy(), PG=PG, sh1=sh1, sh0=sh0, r0=r0)

def montar(f, p, K):
    s = s_de(f); lug = K["lug"]
    # foto
    if f < F_TOQUE: Mf = foto_chao(lug, 0.0)
    elif f < F_PEGA: Mf = foto_chao(lug, p["beta"] * ss((f - F_TOQUE) / (F_PEGA - F_TOQUE)))
    else: Mf = None
    alvo = (Mf if Mf is not None else K["M1"]) @ PIN
    w_ol = ss(f / 14.0) if f < 14 else (1.0 if f <= 56 else 1.0 - ss((f - 56) / 24.0))
    if f > F_PEGA:   # subindo: continua olhando a foto que vem na mão (caminho previsto), soltando até a pose aprovada
        alvo = K["M1"].translation.lerp(MF0.translation, ss((f - F_PEGA) / (F_FIM - F_PEGA)))
    corpo(s, alvo, w_ol, 0, body(p)); ombro(p, s)
    if f > F_PEGA and w_ol > 0:            # subindo: continua olhando a foto (que agora vem na mão) até a pose aprovada
        pass
    # mão esquerda: solta → no joelho conforme agacha
    mao_esq(s)
    # mão direita
    sh = P(M_ + "Arm"); ik2(M_ + "Arm", M_ + "ForeArm", M_ + "Hand", mao_relaxada(M_), sh - U * 0.25 - F * 0.3)
    Rr0 = Wm(M_ + "Hand").to_3x3().normalized(); pr0 = P(M_ + "Hand")
    sh = P(M_ + "Arm")
    if f <= F_DESCE:   # caminho no referencial do ombro (o ombro desce junto): sempre ao alcance
        w = ss((f - 3) / (F_DESCE - 3)); ra_, rb_ = pr0 - sh, K["PG"] - K["sh1"]
        rm_ = ra_.lerp(rb_, 0.5) + L * 0.07 + F * 0.06                    # passa por dentro, à frente da coxa (a cama fica à direita)
        pos = sh + (curva([ra_, rm_, rb_], w) if w > 0 else ra_)
        R = Rr0.to_quaternion().slerp(K["R0"].to_quaternion(), w).to_matrix()
    elif f <= F_TOQUE:
        w = ss((f - F_DESCE) / (F_TOQUE - F_DESCE)); pos = K["PG"].lerp(K["G0"], w); R = K["R0"]
    elif f <= F_PEGA:
        w = ss((f - F_TOQUE) / (F_PEGA - F_TOQUE)); pos = K["G0"].lerp(K["G1"], w) + U * (p.get("bossa", 0.009) * math.sin(math.pi * w)); R = K["R0"].to_quaternion().slerp(K["R1"].to_quaternion(), w).to_matrix()
    else:
        u = ss((f - F_PEGA) / (F_FIM - F_PEGA))
        a_ = K["G1"]; b_ = a_ + U * 0.22 + K["Tb"] * 0.02; d_ = HH0.translation   # sobe reto por cima da foto (longe da cama)
        c_ = b_.lerp(d_, 0.5) + U * 0.04
        pos = curva([a_, b_, c_, d_], u) if u < 1 else d_.copy()
        wr = ss(cl((f - F_PEGA - 3) / (F_FIM - F_PEGA - 6)))
        R = K["R1"].to_quaternion().slerp(HH0.to_3x3().normalized().to_quaternion(), wr).to_matrix()
    if F_PEGA < f:   # subindo: o alvo nunca passa do alcance (compressão suave, sem o braço travar esticado e soltar de repente)
        la_ = (P(M_ + "ForeArm") - P(M_ + "Arm")).length + (P(M_ + "Hand") - P(M_ + "ForeArm")).length; rmax = 0.97 * la_
        v_ = pos - sh; d_ = v_.length; r0_ = 0.88 * rmax
        if d_ > r0_: pos = sh + v_.normalized() * (r0_ + (rmax - r0_) * math.tanh((d_ - r0_) / (rmax - r0_)))
    err = por_mao(M_, pos, R)
    if globals().get("CORRIGIR_QUADRO", True) and 3 <= f <= F_FIM - 6:
        VB = [i for i, d in enumerate(DONO) if d.startswith((M_ + "Hand", M_ + "ForeArm", M_ + "Arm"))]
        for _ in range(10):
            pz = malha_mundo(); zm = min(pz[i].z for i in VB if DONO[i].startswith(M_ + "Hand")) - O.z
            dentro = any(dentro_caixa(pz[i], cs) for i in VB for n_, cs, c_, e_ in caixas_b(lug))
            if zm >= 0.0006 and not dentro: break
            if zm < 0.0006: pos = pos + U * (0.0012 - zm)
            if dentro: pos = pos + L * 0.008
            err = por_mao(M_, pos, R)
        for _ in range(8):                      # braço direito nunca encosta dentro da própria perna (joelho/canela)
            pts_, tris_ = _avaliar()
            dl = dist_regiao(pts_, tris_, {"Right_braco", "Right_antebraco", "Right_mao", "Right_dedo"}, {"Right_coxa", "Right_canela", "Right_pe"})
            if dl >= 0.001: break
            pos = pos + F * (0.002 - dl + 0.003); err = por_mao(M_, pos, R)
    k = 0.0 if f < 20 else (ss((f - 20) / 14) if f < 34 else (1.0 if f < F_TOQUE else (1.0 + ss((f - F_TOQUE) / (F_PEGA - F_TOQUE)) if f < F_PEGA else 2.0)))
    dedos(M_, k)
    if f > F_PEGA: troca_pega(f)   # BB: a pega vira (pinça do chão → foto de pé), dedos e foto juntos
    # emenda final: os últimos quadros chegam EXATAMENTE na pose aprovada (quadro 0)
    if f >= F_FIM - 6:
        w = ss((f - (F_FIM - 6)) / 6.0)
        for pb in G.pose.bones:
            a0 = pb.matrix_basis.copy(); b0 = BASE_OK[pb.name]
            la, ra, sa = a0.decompose(); lb, rb, sb = b0.decompose()
            pb.matrix_basis = Matrix.LocRotScale(la.lerp(lb, w), ra.slerp(rb, w), sa.lerp(sb, w))
        upd()
    if Mf is None: Mf = foto_na_mao_troca(f)
    return Mf, err


# BB 05/11: dedo atravessando o papel (medido na malha) → aquele dedo dobra/estica até não atravessar mais
from collections import Counter as _Ct
def _quem(Mf):
    dg = bpy.context.evaluated_depsgraph_get(); inv = Mf.inverted(); c = _Ct()
    for o in AVM:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); Mw = o.matrix_world; d = _dono(o); loc = {}
        for v in me.vertices:
            if d[v.index].startswith(M_ + "Hand"): loc[v.index] = inv @ (Mw @ v.co)
        for e in me.edges:
            a, b = e.vertices
            if a in loc and b in loc:
                pa, pb_ = loc[a], loc[b]
                if (pa.z > 0) != (pb_.z > 0):
                    t = pa.z / (pa.z - pb_.z); x = pa.x + (pb_.x - pa.x) * t; y = pa.y + (pb_.y - pa.y) * t
                    if abs(x) <= W / 2 and abs(y) <= H / 2: c[d[a]] += 1
        ev.to_mesh_clear()
    return c
_montar0 = montar
ESQ_FIX = json.load(open(BB + "/esq_fix.json")) if os.path.exists(BB + "/esq_fix.json") else {}
AJ_DEDOS = {}; PREV = {"Middle": 0.0, "Index": 0.0}; ESQ = {}
def _cruza_dedo(Mf, dedo):
    c = _quem(Mf); return sum(c.get(f"{M_}Hand{dedo}{k}", 0) for k in (1, 2, 3))
def montar(f, p, K):
    """BB 05/11: (1) dedo que atravessaria o papel dobra/estica o mínimo, mudando ≤ 6°/quadro quando dá (sem salto);
    (2) mão esquerda afastada do tronco/coxa até a pele ficar ≥ 2 mm (medido na malha)"""
    Mf, err = _montar0(f, p, K)
    # (2) mão esquerda
    fo = fora_de("Left"); sh = P("LeftArm"); polo = sh - U * 0.25 - F * 0.3 + fo * 0.2; emp = 0.0
    if ESQ_FIX:   # afastamento já medido e suavizado (sem tremor): um IK só
        emp = ESQ_FIX.get(str(f), 0.0) / 1000.0
        wd = ss((f - 14) / 5.0) * (1.0 - ss((f - 30) / 4.0))          # agachado fundo: para fora e para baixo (medido, q23–26)
        dvz = (fo * 0.006 + F * 0.002).lerp((fo - U).normalized() * 0.006, wd)
        if emp > 0: ik2("LeftArm", "LeftForeArm", "LeftHand", P("LeftHand") + dvz * (emp / 0.006), polo); dedos("Left", 0.0)
    for _ in (range(10 if f < F_FIM - 6 else 0) if not ESQ_FIX else ()):     # na emenda final não mexe
        pts_, tris_ = _avaliar(); d = dist_regiao(pts_, tris_, {"Left_mao", "Left_dedo", "Left_antebraco"}, {"tronco", "Left_coxa", "Right_coxa"})
        if d >= 0.002: break
        emp += 0.006; ik2("LeftArm", "LeftForeArm", "LeftHand", P("LeftHand") + fo * 0.006 + F * 0.002, polo); dedos("Left", 0.0)
    ESQ[f] = round(emp * 1000)
    # (1) dedos
    for dedo in ("Middle", "Index"):
        base = {k: G.pose.bones[f"{M_}Hand{dedo}{k}"].rotation_euler.copy() for k in (1, 2, 3)}
        alvo = PREV[dedo] - math.copysign(min(6.0, abs(PREV[dedo])), PREV[dedo])     # volta devagar para o natural
        cands = sorted(set([alvo] + [float(x) for x in range(-42, 43, 3)]), key=lambda x: (abs(x - alvo), abs(x)))
        for dl in cands:
            for k, fat in ((1, 1.0), (2, 1.0), (3, 0.6)):
                e = base[k].copy(); e.x += math.radians(dl * fat); G.pose.bones[f"{M_}Hand{dedo}{k}"].rotation_euler = e
            upd(); Mf2 = foto_na_mao_troca(f) if f > F_PEGA else Mf
            if _cruza_dedo(Mf2, dedo) == 0:
                Mf = Mf2; PREV[dedo] = dl
                if dl: AJ_DEDOS.setdefault(f, {})[dedo] = dl
                break
    return Mf, err

if ETAPA == "grade":
    p = dict(PRM); melhor, mp = None, None
    for d in (0.22, 0.26, 0.30, 0.34, 0.38):
        for e in (-0.06, -0.02, 0.02, 0.06):
            for psi in (-15, 0, 15):
                for beta in (35, 45, 55):
                    q = dict(p); q.update(d=d, e=e, psi=psi, beta=beta); n = avaliar(q)
                    if melhor is None or n < melhor: melhor, mp = n, q
    json.dump(mp, open(PRM_ARQ, "w")); print("GRADE", {k: round(v, 3) for k, v in mp.items()}, avaliar(mp, True))

if ETAPA == "busca":
    p = dict(PRM); melhor = avaliar(p)
    p.setdefault("SH", 10.0)
    passos = dict(d=0.05, e=0.05, psi=12.0, DH=0.06, HB=0.05, TP=10.0, TS=4.0, JOE=0.04, SH=6.0, beta=8.0, LAT=6.0)
    LIM = dict(d=(0.18, 0.70), e=(-0.30, 0.40), psi=(-50, 50), DH=(0.05, 0.50), HB=(0.0, 0.30), TP=(0, 95), TS=(0, 20), JOE=(0, 0.12), SH=(0, 22), beta=(18, 70), LAT=(0, 28))
    for rodada in range(globals().get('RODADAS', 5)):
        for k in passos:
            for sgn in (1, -1):
                q = dict(p); q[k] = min(LIM[k][1], max(LIM[k][0], q[k] + sgn * passos[k]))
                n = avaliar(q)
                if n < melhor: melhor, p = n, q
        passos = {k: v * 0.6 for k, v in passos.items()}
    json.dump(p, open(PRM_ARQ, "w"))
    print("PRM", {k: round(v, 3) for k, v in p.items()})
    print("NOTA", avaliar(p, True))

if ETAPA == "ver":
    print("F", F, "L", L, "U", U, "O", O, "PIN", PIN)
    print("NOTA", avaliar(PRM, True))


FORA_COT["Right"] = 0.04
if ETAPA == "gerar":
    p = PRM; K = chaves(p)
    # ajuste do toque: a pele mais baixa da mão a +1 mm do chão no quadro do toque (dz0) — medido, não estimado
    p["dz0"] = 0.0; K = chaves(p)
    for _ in range(5):
        _, et = montar(F_TOQUE, p, K); pts = malha_mundo(); zmin = min(pts[i].z for i in VERT_MAO) - O.z
        if et > 0.003: print("toque: alcance %.0f mm (ajustando a altura)" % (et * 1000))
        p["dz0"] = p.get("dz0", 0.0) + (0.0018 - zmin); K = chaves(p)
    old = bpy.data.actions.get(NOME)
    if old: bpy.data.actions.remove(old)
    acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = None
    fa_old = bpy.data.actions.get(NOME + "_foto")
    if fa_old: bpy.data.actions.remove(fa_old)
    foto.animation_data.action = None; foto.rotation_mode = 'QUATERNION'
    rel, pior_err, rel_med = [], 0.0, []
    for f in range(N_TOT):
        Mf, err = montar(min(f, F_FIM), p, K); pior_err = max(pior_err, err if f < F_FIM - 6 else 0.0)
        if err > 0.004 and f < F_FIM - 6: rel_med.append((f, round(err * 1000)))
        G.animation_data.action = acao
        for pb in G.pose.bones:
            pb.keyframe_insert("location", frame=f)
            pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
        G.animation_data.action = None
        foto.matrix_world = Mf; foto.keyframe_insert("location", frame=f); foto.keyframe_insert("rotation_quaternion", frame=f)
    foto.animation_data.action.name = NOME + "_foto"; foto.animation_data.action.use_fake_user = True
    G.animation_data.action = acao
    sc.frame_start = 0; sc.frame_end = N_TOT - 1; sc.frame_set(0)
    json.dump(p, open(PRM_ARQ, "w"))
    print("alcance falhou (quadro, mm):", rel_med)
    print("gerada", NOME, N_TOT, "quadros; erro de alcance da mão até a emenda ≤ %.1f mm" % (pior_err * 1000))
