# t17 rodada17 — corrige SÓ contato/deslize/penetração de um clipe (ação <n>_ANTES -> <n>_CHAO1611), mantendo o movimento aprovado:
#  1) corpo inteiro sobe L(f) (quadril): o tênis do JOGO (2,1 cm mais fundo que o pé do Blender) pisa a +0,5 mm; deitado, o corpo encosta a +0,5 mm
#  2) pé apoiado (pé do Default <= 10 mm no aprovado) fica PRESO: ponto de contato da sola sem deslize (correção xy integrada); IK de 2 ossos
#     (coxa/canela no mesmo plano do joelho aprovado; pé com a MESMA orientação do aprovado) e altura exata da sola (+0,5 mm)
#  3) mão que encosta no chão (pegar): IK do braço até +0,5 mm (mão com a mesma orientação)
#  Parâmetros (definidos antes do exec): NOME; opcionais SEM_PRENDER = {(lado, quadro_inicial_da_janela)}, ANCORA = {(lado, ini): 'ini'|'fim'}
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/lib.py", encoding="utf-8").read())
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/base.py", encoding="utf-8").read())
from mathutils import Matrix, Vector, Quaternion
sc.render.fps = 30
MARG = 0.0005
APOIO_PE = 0.010
N = NOME
_ANC = globals().get('ANCORA', {})
ant = bpy.data.actions[N + '_ANTES']; G.animation_data.action = ant
f0, f1 = map(int, ant.frame_range); FR = list(range(f0, f1 + 1)); K = len(FR)
M0 = [matrizes(G, f) for f in FR]
Q = [quadro(f) for f in FR]
LADOS = ('Left', 'Right')


def suav(x, r):
    out = []
    for i in range(len(x)):
        a, b = max(0, i - r), min(len(x), i + r + 1); w = [1 - abs(j - i) / (r + 1) for j in range(a, b)]
        out.append(sum(x[j] * ww for j, ww in zip(range(a, b), w)) / sum(w))
    return out


def ss(t):
    t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


apoio = {l: [Q[k]['pe_' + l] <= APOIO_PE for k in range(K)] for l in LADOS}


def janelas(fl):
    js = []; a = None
    for k in range(K):
        if fl[k] and a is None: a = k
        if not fl[k] and a is not None: js.append((a, k - 1)); a = None
    if a is not None: js.append((a, K - 1))
    return [j for j in js if j[1] > j[0]]


# ---- 1) deslize. Por janela de apoio do aprovado (pé do Default <= 10 mm):
#   PRENDER: o ponto de contato da sola (vértice mais baixo do tênis do jogo) fica parado (correção xy = - velocidade integrada).
#   PASSO (deriva > 60 mm, ou a janela encosta nas duas pontas do clipe e termina > 10 mm longe de onde começou): o pé fica preso antes,
#     dá UM passo (sobe e anda) no trecho em que o aprovado escorregava e fica preso depois. Com o peso nos pés (em pé), os dois pés não
#     sobem juntos: o esquerdo vai na 1ª metade do trecho e o direito na 2ª.
_MODO = globals().get('MODO', {})
ATRASO = globals().get('ATRASO', True)    # passo: só anda depois de subir e para antes de pousar
EMENDA = globals().get('EMENDA', False)
def vel(l, k):
    i = Q[k][l][1]; d = Q[k]['tv'][i] - Q[k - 1]['tv'][i]; d.z = 0; return d
PC = {}
for l in LADOS:                       # trajetória do ponto de contato do aprovado (integrada)
    p = [Vector((0, 0, 0))]
    for k in range(1, K): p.append(p[-1] + vel(l, k))
    PC[l] = p
caminho = {}
for l in LADOS:
    acc = [0.0]
    for k in range(1, K): acc.append(acc[-1] + (M0[k][l + 'Foot'].translation - M0[k - 1][l + 'Foot'].translation).length)
    caminho[l] = acc
C = {l: [None] * K for l in LADOS}; LEV = {l: [0.0] * K for l in LADOS}; FIRME = {l: list(apoio[l]) for l in LADOS}; MODOS = {}
PASSOS = {}
for l in LADOS:
    for a, b in janelas(apoio[l]):
        anc0 = 'fim' if (b == K - 1 and a > 0) else 'ini'
        ref = PC[l][b] if anc0 == 'fim' else PC[l][a]
        deriva = max((PC[l][k] - ref).length for k in range(a, b + 1))
        liquido = (PC[l][b] - PC[l][a]).length
        ambas = (a == 0 and b == K - 1 and liquido > 0.010)
        modo = _MODO.get((l, a), 'passo' if (ambas or deriva > 0.060) else 'prender')
        MODOS[(l, a, b)] = (modo, round(deriva * 1000, 1), round(liquido * 1000, 1))
        if modo == 'prender':
            anc = _ANC.get((l, a), anc0)
            ref = PC[l][anc] if isinstance(anc, int) else (PC[l][b] if anc == 'fim' else PC[l][a])
            for k in range(a, b + 1): C[l][k] = ref - PC[l][k]
        else:
            # trecho do escorregão: de 10 % a 90 % do caminho do ponto de contato
            cum = [0.0]
            for k in range(a + 1, b + 1): cum.append(cum[-1] + vel(l, k).length)
            tot = cum[-1]
            # trecho do passo = o maior grupo de quadros em que o ponto de contato anda > 1 mm/quadro (buracos de até 2 quadros juntam)
            mv = [k for k in range(a + 1, b + 1) if vel(l, k).length > 0.001]
            grupos = []
            for k in mv:
                if grupos and k - grupos[-1][-1] <= 3: grupos[-1].append(k)
                else: grupos.append([k])
            gmax = max(grupos, key=lambda g_: sum(vel(l, k).length for k in g_)) if grupos else [a, b]
            s0 = max(a, gmax[0] - 2); s1 = min(b, gmax[-1] + 1)
            PASSOS[(l, a, b)] = [max(a, s0 - 1), min(b, s1 + 1)]
# peso nos pés: os dois passos ao mesmo tempo viram um de cada vez (esquerdo e depois direito)
pe_l = [(k, v) for k, v in PASSOS.items() if k[0] == 'Left']; pe_r = [(k, v) for k, v in PASSOS.items() if k[0] == 'Right']
for (kl, vl) in pe_l:
    for (kr, vr) in pe_r:
        if vl[0] < vr[1] and vr[0] < vl[1]:
            m0, m1 = min(vl[0], vr[0]), max(vl[1], vr[1])
            em_pe = sum(w_ for w_ in [ss((Q[k]['corpo'][0] - 0.010) / 0.050) for k in range(m0, m1 + 1)]) / (m1 - m0 + 1) > 0.5
            if em_pe and m1 - m0 >= 8:
                meio = (m0 + m1) // 2
                vl[0], vl[1] = m0, meio + 1; vr[0], vr[1] = meio - 1, m1
for (l, a, b), (s0, s1) in PASSOS.items():
    t0 = PC[l][a]; t1 = PC[l][b] if (b == K - 1 and a > 0) or (a == 0 and b == K - 1 and False) else PC[l][s1]
    if b == K - 1: t1 = PC[l][b]
    dist = (t1 - t0).length; h = 0.015 if dist < 0.05 else 0.022
    if sum(Q[k]['corpo'][0] for k in range(s0, s1 + 1)) / (s1 - s0 + 1) < 0.05: h = 0.012   # deitado: passo rasteiro
    for k in range(a, b + 1):
        if k <= s0: T = t0
        elif k >= s1: T = t1
        else:
            t = (k - s0) / (s1 - s0)
            sobe = (s0 > a or a == 0) or not EMENDA; pousa = (s1 < b or b == K - 1) or not EMENDA   # emenda: passo que continua no ar
            u0 = 0.2 if (sobe and ATRASO) else 0.0; u1 = 0.8 if (pousa and ATRASO) else 1.0
            T = t0.lerp(t1, ss((t - u0) / (u1 - u0)))                       # só anda depois de subir e para antes de pousar
            LEV[l][k] = h * min(1.0, ss(t / 0.2) if sobe else 1.0, ss((1 - t) / 0.2) if pousa else 1.0); FIRME[l][k] = False
        C[l][k] = T - PC[l][k]
    sobe = (s0 > a or a == 0) or not EMENDA; pousa = (s1 < b or b == K - 1) or not EMENDA
    for j in range(1, 5):                      # emenda com o pé no ar: a altura do passo continua e some devagar fora da janela
        if not sobe and a - j >= 0: LEV[l][a - j] = max(LEV[l][a - j], h * ss(1 - j / 5))
        if not pousa and b + j < K: LEV[l][b + j] = max(LEV[l][b + j], h * ss(1 - j / 5))
for l in LADOS:
    c = C[l]
    pontos = [(k, c[k]) for k in range(K) if c[k] is not None]
    for k in range(K):
        if c[k] is not None: continue
        ant_ = [p for p in pontos if p[0] < k]; dep = [p for p in pontos if p[0] > k]
        A = ant_[-1] if ant_ else (0, Vector((0, 0, 0))); B = dep[0] if dep else (K - 1, Vector((0, 0, 0)))
        if A[0] == B[0]: c[k] = A[1].copy(); continue
        den = caminho[l][B[0]] - caminho[l][A[0]]
        t = (caminho[l][k] - caminho[l][A[0]]) / den if den > 0.001 else (k - A[0]) / (B[0] - A[0])
        c[k] = A[1].lerp(B[1], ss(t))

# ---- 2) altura: L (corpo todo) e dz por pé. Em pé (perna reta) o corpo sobe; agachado/deitado o pé sobe pelo joelho (IK)
def flex_joelho(k, l):
    t = M0[k][l + 'Leg'].translation - M0[k][l + 'UpLeg'].translation; s_ = M0[k][l + 'Foot'].translation - M0[k][l + 'Leg'].translation
    return math.degrees(t.angle(s_))
corpo = [Q[k]['corpo'][0] for k in range(K)]
need_body = [max(0.0, MARG - z) for z in corpo]
w_corpo = [ss((z - 0.010) / 0.050) for z in corpo]
need_pe = []
for k in range(K):
    pl = [l for l in LADOS if apoio[l][k]]
    need_pe.append(max(0.0, MARG - max(Q[k][l][0] for l in pl)) if pl else 0.0)
# em pé/agachado (corpo longe do chão) o corpo TODO sobe (juntas iguais ao aprovado); deitado o corpo encosta (+0,5 mm) e pode subir
# no máximo +7 mm (contato <= 8 mm) para ajudar o calcanhar; o resto o pé sobe pelo joelho (IK)
Lr = [max(need_body[k], w_corpo[k] * need_pe[k], (1 - w_corpo[k]) * min(need_body[k] + 0.007, need_pe[k])) for k in range(K)]
Ls = suav(Lr, 3)
L = [max(Ls[k], need_body[k]) for k in range(K)]
DZ = {}
for l in LADOS:
    raw = [MARG - (Q[k][l][0] + L[k]) for k in range(K)]
    # no ar: mantém a folga que o pé tinha no aprovado (pé do Default), até 12 mm — o tênis do jogo não arrasta onde o pé do Blender voava
    folga = [max(MARG, min(Q[k]['pe_' + l], 0.012)) for k in range(K)]
    lo = [max(0.0, folga[k] - (Q[k][l][0] + L[k])) for k in range(K)]
    s = suav([raw[k] if FIRME[l][k] else lo[k] for k in range(K)], 2)
    DZ[l] = [raw[k] if FIRME[l][k] else max(s[k], lo[k]) + LEV[l][k] for k in range(K)]
# peso da orientação: pé preso = orientação do aprovado no MUNDO (sola no chão); pé no ar/passo = orientação do aprovado em relação à CANELA
W_LOCAL = {l: [0.0] * K for l in LADOS}   # pé sempre com a orientação do aprovado no mundo (girar com a canela afundava a ponta)

# ---- 3) mãos (só onde a mão encostava no chão no aprovado, ou entraria)
DZM = {}
for l in LADOS:
    mz = [Q[k]['mao_' + l][0] for k in range(K)]
    toca = [z <= APOIO_PE for z in mz]
    raw = [MARG - (mz[k] + L[k]) for k in range(K)]
    s = suav([raw[k] if toca[k] else max(0.0, raw[k]) for k in range(K)], 2)
    DZM[l] = [raw[k] if toca[k] else max(0.0, s[k], raw[k]) for k in range(K)]
    if max(abs(x) for x in DZM[l]) < 1e-5: DZM[l] = None


def ik2(H, K0, A0, A1, prev_n):
    l1 = (K0 - H).length; l2 = (A0 - K0).length
    d = (A1 - H).length; dmax = l1 + l2 - 1e-4; dmin = abs(l1 - l2) + 1e-4; lim = False
    if d > dmax: A1 = H + (A1 - H).normalized() * dmax; d = dmax; lim = True
    if d < dmin: A1 = H + (A1 - H).normalized() * dmin; d = dmin; lim = True
    u = (A1 - H) / d
    v = (K0 - H) - u * (K0 - H).dot(u)
    if v.length < 1e-6: v = prev_n.copy()
    v.normalize()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    return H + u * a + v * h, A1, lim, v


def girar(M, piv, R):
    T = Matrix.Translation(piv) @ R.to_matrix().to_4x4() @ Matrix.Translation(-piv)
    return T @ M


LIM_T = (-20.0, 35.0)
def _ang_rest(l):
    b = G.data.bones; sr = b[l + 'Foot'].head_local - b[l + 'Leg'].head_local; fr = b[l + 'ToeBase'].head_local - b[l + 'Foot'].head_local
    return math.degrees(sr.angle(fr))
A_REST = {l: _ang_rest(l) for l in LADOS}
def tornozelo(s_, f_, l): return -(math.degrees(s_.angle(f_)) - A_REST[l])
TORN = []
def construir():
    novo = []; limites = []; giros = []
    for k in range(K):
        M = M0[k]; B0 = basis_de(M)
        alvo = {}
        up = Vector((0, 0, L[k]))
        alvo['Hips'] = Matrix.Translation(up) @ M['Hips']
        for l in LADOS:
            H = M[l + 'UpLeg'].translation + up; K0 = M[l + 'Leg'].translation + up; A0 = M[l + 'Foot'].translation + up
            dA = Vector((C[l][k].x, C[l][k].y, DZ[l][k]))
            A1 = A0 + dA
            if (A1 - A0).length < 1e-6: continue
            Mf = Matrix.Translation(up + dA) @ M[l + 'Foot']          # pé: orientação do aprovado, no lugar novo
            K1, A1b, lim, _ = ik2(H, K0, A0, A1, Vector((0, -1, 0)))
            if False and FIRME[l][k]:
                # (desligado: virava deslize) pé preso: acompanha o giro (em volta da vertical) do plano da perna, pivotando no PONTO DE CONTATO (não escorrega)
                n0 = (K0 - H).cross(A0 - K0); n1 = (K1 - H).cross(A1b - K1); n0.z = 0; n1.z = 0
                if n0.length > 1e-6 and n1.length > 1e-6:
                    th = math.atan2(n0.cross(n1).z, n0.dot(n1))
                    if abs(th) > math.radians(0.5):
                        Pc = Q[k]['tv'][Q[k][l][1]] + up + dA
                        Rz = Quaternion((0, 0, 1), th)
                        Mf = girar(Mf, Pc, Rz); A1 = Mf.translation.copy(); giros.append(round(math.degrees(th), 1))
                        K1, A1b, lim, _ = ik2(H, K0, A0, A1, Vector((0, -1, 0)))
            if lim: limites.append((FR[k], l, round((A1 - A1b).length * 1000, 1)))
            R1 = (K0 - H).rotation_difference(K1 - H)
            Mu = girar(Matrix.Translation(up) @ M[l + 'UpLeg'], H, R1)
            s1 = R1 @ (A0 - K0); R2 = s1.rotation_difference(A1b - K1)
            Ml = girar(girar(Matrix.Translation(up) @ M[l + 'Leg'], H, R1), K1, R2)
            Mf = Matrix.Translation(A1b - Mf.translation) @ Mf
            # tornozelo: canela nova × pé; se sair do limite humano (ou do que o aprovado já tinha):
            #   pé no ar -> o pé gira em volta do tornozelo; pé preso -> gira em volta da BORDA DE APOIO da sola (ponta se a canela
            #   passou da dorsiflexão: o calcanhar sobe; calcanhar se passou da flexão plantar) — o ponto de contato não escorrega
            fv0 = M[l + 'ToeBase'].translation - M[l + 'Foot'].translation
            T0 = tornozelo(M[l + 'Foot'].translation - M[l + 'Leg'].translation, fv0, l)
            lo_ = min(LIM_T[0], T0) + 0.5; hi_ = max(LIM_T[1], T0) - 0.5
            for _it in range(3):
                Rf = Mf.to_quaternion() @ M[l + 'Foot'].to_quaternion().inverted()
                fv = Rf @ fv0; sv = A1b - K1; T1 = tornozelo(sv, fv, l)
                if lo_ <= T1 <= hi_: break
                Tb = lo_ if T1 < lo_ else hi_
                n_ = sv.cross(fv)
                if n_.length < 1e-6: break
                dlt = math.radians((A_REST[l] - Tb) - math.degrees(sv.angle(fv))); Rq = Quaternion(n_.normalized(), dlt)
                if not FIRME[l][k]:
                    Mf = girar(Mf, A1b, Rq); TORN.append((FR[k], l, round(T1, 1), round(Tb, 1), 'ar')); break
                # pé preso: pivô na borda da sola (vértices do tênis a <= 5 mm do mais baixo), na frente (ponta) ou atrás (calcanhar)
                desl_ = up + dA
                tvk = [Rf @ (Q[k]['tv'][i] - M[l + 'Foot'].translation) + M[l + 'Foot'].translation + desl_ + (A1b - (M[l + 'Foot'].translation + desl_)) for i in IT[l]]
                zmin = min(v.z for v in tvk); sola = [v for v in tvk if v.z <= zmin + 0.005]
                frente = Vector((fv.x, fv.y, 0)).normalized()
                Pv = max(sola, key=lambda v: v.dot(frente)) if T1 < lo_ else min(sola, key=lambda v: v.dot(frente))
                Mf = girar(Mf, Pv, Rq); A1 = Mf.translation.copy()
                K1, A1b, lim, _ = ik2(H, K0, A0, A1, Vector((0, -1, 0)))
                Mf = Matrix.Translation(A1b - Mf.translation) @ Mf
                R1 = (K0 - H).rotation_difference(K1 - H)
                Mu = girar(Matrix.Translation(up) @ M[l + 'UpLeg'], H, R1)
                s1 = R1 @ (A0 - K0); R2 = s1.rotation_difference(A1b - K1)
                Ml = girar(girar(Matrix.Translation(up) @ M[l + 'Leg'], H, R1), K1, R2)
                TORN.append((FR[k], l, round(T1, 1), round(Tb, 1), 'preso'))
            alvo[l + 'UpLeg'] = Mu; alvo[l + 'Leg'] = Ml; alvo[l + 'Foot'] = Mf
        for l in LADOS:
            if DZM[l] is None or abs(DZM[l][k]) < 1e-6: continue
            S = M[l + 'Arm'].translation + up; E0 = M[l + 'ForeArm'].translation + up; W0 = M[l + 'Hand'].translation + up
            W1 = W0 + Vector((0, 0, DZM[l][k]))
            E1, W1b, lim, _ = ik2(S, E0, W0, W1, Vector((0, 0, -1)))
            if lim: limites.append((FR[k], 'mao_' + l, round((W1 - W1b).length * 1000, 1)))
            R1 = (E0 - S).rotation_difference(E1 - S)
            Ma = girar(Matrix.Translation(up) @ M[l + 'Arm'], S, R1)
            s1 = R1 @ (W0 - E0); R2 = s1.rotation_difference(W1b - E1)
            Mfa = girar(girar(Matrix.Translation(up) @ M[l + 'ForeArm'], S, R1), E1, R2)
            Mh = Matrix.Translation(up) @ M[l + 'Hand']; Mh = Matrix.Translation(W1b - Mh.translation) @ Mh
            alvo[l + 'Arm'] = Ma; alvo[l + 'ForeArm'] = Mfa; alvo[l + 'Hand'] = Mh
        Mn = {}
        for n in _ordem():
            b = G.data.bones[n]
            if n in alvo: Mn[n] = alvo[n]
            elif b.parent is None: Mn[n] = b.matrix_local @ B0[n]
            else:
                P = b.parent; Mn[n] = Mn[P.name] @ P.matrix_local.inverted() @ b.matrix_local @ B0[n]
        novo.append((FR[k], Mn))
    return novo, limites, giros


# constrói, mede a sola do tênis do jogo no resultado e sobe o pé onde ainda entra (até 3 voltas)
voltas = []
for volta in range(6):
    TORN.clear(); novo, limites, giros = construir()
    gravar_acao(N + '_CHAO1611', novo)
    if volta == 5: break
    G.animation_data.action = bpy.data.actions[N + '_CHAO1611']
    falta = {l: [0.0] * K for l in LADOS}; pior = 0.0
    for k in range(K):
        sc.frame_set(FR[k]); bpy.context.view_layer.update(); tv = vs(TEN)
        for l in LADOS:
            z = min(tv[i].z for i in IT[l]); falta[l][k] = max(0.0, MARG - z); pior = max(pior, falta[l][k])
    voltas.append(round(pior * 1000, 2))
    if pior < 0.0002: break
    for l in LADOS:
        f2 = [max(falta[l][j] for j in range(max(0, k - 1), min(K, k + 2))) for k in range(K)]
        f2 = suav(f2, 1)
        DZ[l] = [DZ[l][k] + max(falta[l][k], f2[k]) for k in range(K)]

result = dict(nome=N, L_mm=(round(min(L) * 1000, 1), round(max(L) * 1000, 1)),
              c_max_mm={l: round(max(v.length for v in C[l]) * 1000, 1) for l in LADOS},
              dz_mm={l: (round(min(DZ[l]) * 1000, 1), round(max(DZ[l]) * 1000, 1)) for l in LADOS},
              maos={l: (None if DZM[l] is None else (round(min(DZM[l]) * 1000, 1), round(max(DZM[l]) * 1000, 1))) for l in LADOS},
              modos={f'{k[0]} {k[1]}-{k[2]}': v for k, v in MODOS.items()}, passos={f'{k[0]} {k[1]}-{k[2]}': v for k, v in PASSOS.items()}, limites=limites[:20], n_lim=len(limites), voltas_mm=voltas, giros_pe=(min(giros), max(giros), len(giros)) if giros else None, tornozelo_ajustado=len(TORN), torn_ex=TORN[:6])
