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


# ---- 1) deslize. Por janela de apoio do aprovado: PRENDER (ponto de contato da sola parado; correção xy integrada da velocidade do
#      vértice mais baixo do tênis do jogo) ou PASSO (janela que encosta nas duas pontas do clipe com deriva, ou deriva > 40 mm: o pé
#      sai do chão 12 mm enquanto anda e só pisa parado — não há contato escorregando)
V_MOV = 0.0015      # m/quadro (4,5 cm/s): acima disso o ponto de contato "anda"
H_PASSO = 0.012
_MODO = globals().get('MODO', {})
def vel(l, k):
    i = Q[k][l][1]; d = Q[k]['tv'][i] - Q[k - 1]['tv'][i]; d.z = 0; return d
def integrar(l, a, b, anc):
    cc = [Vector((0, 0, 0)) for _ in range(b - a + 1)]
    if anc == 'ini':
        for k in range(a + 1, b + 1): cc[k - a] = cc[k - a - 1] - vel(l, k)
    else:
        for k in range(b - 1, a - 1, -1): cc[k - a] = cc[k - a + 1] + vel(l, k + 1)
    return cc
caminho = {}
for l in LADOS:
    acc = [0.0]
    for k in range(1, K): acc.append(acc[-1] + (M0[k][l + 'Foot'].translation - M0[k - 1][l + 'Foot'].translation).length)
    caminho[l] = acc
C = {}; LEV = {}; FIRME = {}; MODOS = {}
for l in LADOS:
    c = [None] * K; lev = [0.0] * K; firme = list(apoio[l])
    for a, b in janelas(apoio[l]):
        anc0 = 'fim' if (b == K - 1 and a > 0) else 'ini'
        teste = integrar(l, a, b, anc0); deriva = max(v.length for v in teste)
        ambas = (a == 0 and b == K - 1 and deriva > 0.010)
        modo = _MODO.get((l, a), 'passo' if (ambas or deriva > 0.040) else 'prender')
        MODOS[(l, a, b)] = (modo, round(deriva * 1000, 1))
        if modo == 'prender':
            anc = _ANC.get((l, a), anc0)
            for k, v in zip(range(a, b + 1), integrar(l, a, b, anc)): c[k] = v
            continue
        mov = [False] * K
        for k in range(a + 1, b + 1):
            if vel(l, k).length > V_MOV: mov[k] = mov[k - 1] = True
        mov2 = [any(mov[j] for j in range(max(a, k - 1), min(b, k + 1) + 1)) for k in range(K)]
        for k in range(a, b + 1):
            if mov2[k]: firme[k] = False
        env = suav([1.0 if mov2[k] and a <= k <= b else 0.0 for k in range(K)], 2)
        for k in range(a, b + 1): lev[k] = max(lev[k], H_PASSO * min(1.0, 1.6 * env[k]))
        # trechos parados dentro da janela: presos
        sub = [];  x = None
        for k in range(a, b + 2):
            st = (k <= b and not mov2[k])
            if st and x is None: x = k
            if not st and x is not None: sub.append((x, k - 1)); x = None
        for x0, x1 in sub:
            anc = 'fim' if (x1 == K - 1 and x0 > 0) else 'ini'
            for k, v in zip(range(x0, x1 + 1), integrar(l, x0, x1, anc) if x1 > x0 else [Vector((0, 0, 0))]): c[k] = v
    pontos = [(k, c[k]) for k in range(K) if c[k] is not None]
    for k in range(K):
        if c[k] is not None: continue
        ant_ = [p for p in pontos if p[0] < k]; dep = [p for p in pontos if p[0] > k]
        A = ant_[-1] if ant_ else (0, Vector((0, 0, 0))); B = dep[0] if dep else (K - 1, Vector((0, 0, 0)))
        if A[0] == B[0]: c[k] = A[1].copy(); continue
        den = caminho[l][B[0]] - caminho[l][A[0]]
        t = (caminho[l][k] - caminho[l][A[0]]) / den if den > 0.001 else (k - A[0]) / (B[0] - A[0])
        c[k] = A[1].lerp(B[1], ss(t))
    C[l] = c; LEV[l] = lev; FIRME[l] = firme

# ---- 2) altura: L (corpo todo) e dz por pé. Em pé (perna reta) o corpo sobe; agachado/deitado o pé sobe pelo joelho (IK)
def flex_joelho(k, l):
    t = M0[k][l + 'Leg'].translation - M0[k][l + 'UpLeg'].translation; s_ = M0[k][l + 'Foot'].translation - M0[k][l + 'Leg'].translation
    return math.degrees(t.angle(s_))
corpo = [Q[k]['corpo'][0] for k in range(K)]
need_body = [max(0.0, MARG - z) for z in corpo]
w_corpo = [ss((z - 0.010) / 0.050) for z in corpo]
need_pe = []; w_reto = []
for k in range(K):
    pl = [l for l in LADOS if FIRME[l][k]]
    need_pe.append(max(0.0, MARG - max(Q[k][l][0] for l in pl)) if pl else 0.0)
    w_reto.append(1.0 - ss((min(flex_joelho(k, l) for l in pl) - 20.0) / 30.0) if pl else 1.0)
Lr = [max(need_body[k], w_corpo[k] * w_reto[k] * need_pe[k]) for k in range(K)]
Ls = suav(Lr, 3)
L = [max(Ls[k], need_body[k]) for k in range(K)]
DZ = {}
for l in LADOS:
    raw = [MARG - (Q[k][l][0] + L[k]) for k in range(K)]
    lo = [max(0.0, r) for r in raw]
    s = suav([raw[k] if FIRME[l][k] else lo[k] for k in range(K)], 2)
    DZ[l] = [raw[k] if FIRME[l][k] else max(s[k], lo[k]) + LEV[l][k] for k in range(K)]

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


novo = []; limites = []
for k in range(K):
    M = M0[k]; B0 = basis_de(M)
    alvo = {}
    up = Vector((0, 0, L[k]))
    alvo['Hips'] = Matrix.Translation(up) @ M['Hips']
    for l in LADOS:
        H = M[l + 'UpLeg'].translation + up; K0 = M[l + 'Leg'].translation + up; A0 = M[l + 'Foot'].translation + up
        A1 = A0 + Vector((C[l][k].x, C[l][k].y, DZ[l][k]))
        if (A1 - A0).length < 1e-6: continue
        K1, A1b, lim, _ = ik2(H, K0, A0, A1, Vector((0, -1, 0)))
        if lim: limites.append((FR[k], l, round((A1 - A1b).length * 1000, 1)))
        R1 = (K0 - H).rotation_difference(K1 - H)
        Mu = girar(Matrix.Translation(up) @ M[l + 'UpLeg'], H, R1)
        s1 = R1 @ (A0 - K0); R2 = s1.rotation_difference(A1b - K1)
        Ml = girar(girar(Matrix.Translation(up) @ M[l + 'Leg'], H, R1), K1, R2)
        Mf = Matrix.Translation(up) @ M[l + 'Foot']; Mf = Matrix.Translation(A1b - Mf.translation) @ Mf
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
gravar_acao(N + '_CHAO1611', novo)
result = dict(nome=N, L_mm=(round(min(L) * 1000, 1), round(max(L) * 1000, 1)),
              c_max_mm={l: round(max(v.length for v in C[l]) * 1000, 1) for l in LADOS},
              dz_mm={l: (round(min(DZ[l]) * 1000, 1), round(max(DZ[l]) * 1000, 1)) for l in LADOS},
              maos={l: (None if DZM[l] is None else (round(min(DZM[l]) * 1000, 1), round(max(DZM[l]) * 1000, 1))) for l in LADOS},
              modos={f'{k[0]} {k[1]}-{k[2]}': v for k, v in MODOS.items()}, limites=limites[:20], n_lim=len(limites))
