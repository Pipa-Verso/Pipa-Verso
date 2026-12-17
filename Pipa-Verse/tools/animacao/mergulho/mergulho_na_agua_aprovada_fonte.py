# Mergulho de cabeça EM PÉ DENTRO DO LAGO (06/10/2026; pedido do Eduardo: "precisa ser disparado mesmo que o avatar esteja já
# dentro do lago"). Variação do mergulho_cabeca_APROVADA (gerador copiado; o aprovado não é tocado): pés no FUNDO do lago,
# água na cintura (0,65 m acima dos pés) -> agacha (água no peito), braços para trás -> empurra o fundo com as pernas,
# braços à frente -> sai em arco por cima da água -> entra de cabeça ~1 m à frente, raso, e nivela logo para não bater no
# fundo -> 1 braçada de peito submersa -> flecha (emenda no nado submerso). Grava SÓ a ação "mergulho_na_agua".
# Mergulho de cabeça da borda (06/10/2026) — natação, etapa 3 (depois de boiar_APROVADA e nadar_APROVADA).
# Esqueleto Genies (natacao_genies.blend, fila tools/animacao/fila_natacao). Grava SÓ a ação "mergulho_cabeca" (nova).
# Mergulho raso de borda (o que uma pessoa faz num lago de ~1 m): em pé na borda, dedos na quina ->
#   contra-movimento (joelhos dobram, quadril vai para trás, tronco inclina, braços vão para trás) ->
#   impulso (pernas estendem, calcanhar sobe girando na bola do pé, braços vêm para a frente e travam acima da cabeça,
#   cabeça entre os braços) -> voo balístico (gravidade 9,81, corpo gira por inércia) -> entra MÃOS PRIMEIRO ->
#   debaixo d'água o corpo vira leme: arrasto quadrático, empuxo ~ peso, a trajetória segue o eixo do corpo,
#   costas arqueiam para nivelar -> deslize em flecha, raso.
# Física por integração numérica (passo 1/300 s). Tornozelo dentro da LEI (-35..+20) por bissecção contínua
# (nada de busca em degraus por quadro, para não tremer). Referências só no Blender: Margem_ref, Agua_mergulho_ref, Fundo_ref.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
BASE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\natacao\base_genies.py"
src = open(BASE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, BASE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]; curva = g["curva"]; ss = g["ss"]
O, F, L, U, EIXO, RF, ANG0 = g["O"], g["F"], g["L"], g["U"], g["EIXO"], g["RF"], g["ANG0"]
D_BOLA, H_ANK = g["D_BOLA"], g["H_ANK"]
sc = bpy.context.scene
NOME = "mergulho_na_agua"; FPS = 30
MARGEM = globals().get("MARGEM", -0.65)   # NEGATIVO: a água está 0,65 m ACIMA dos pés (no fundo do lago)
_ = 0     # borda acima d'água (lago do Parque: borda z 0, água -0,12)
AGUA = O.z - MARGEM
GRAV = 9.81
V_TO = globals().get("V_TO", (2.6, 0.5))    # velocidade do quadril na saída (frente, cima) m/s
KD = 0.8                                     # arrasto quadrático na água (1/m), corpo em flecha
T_FIM = 2.6
N = int(T_FIM * FPS) + 1

for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
HIP_REP = P("Hips") - O
LEGA = (P("LeftLeg") - P("LeftUpLeg")).length + (P("LeftFoot") - P("LeftLeg")).length
BOLA = {l: Vector((P(l + "ToeBase").x, P(l + "ToeBase").y, O.z + 0.014)) for l in ("Left", "Right")}
ANK_DA_BOLA = -F * D_BOLA + U * (H_ANK - 0.014)
dg = bpy.context.evaluated_depsgraph_get(); MESH = bpy.data.objects["Default"]; me = MESH.evaluated_get(dg).to_mesh()
BORDA_F = max((MESH.matrix_world @ v.co - O).dot(F) for v in me.vertices if (MESH.matrix_world @ v.co).z < O.z + 0.06)
MESH.evaluated_get(dg).to_mesh_clear()
def fora(l): return L if l == "Left" else -L
def sg(l): return 1.0 if l == "Left" else -1.0

def spline(knots, t):
    """Hermite C1 com tangentes por diferença central (sem degraus)."""
    if t <= knots[0][0]: return knots[0][1]
    if t >= knots[-1][0]: return knots[-1][1]
    i = max(k for k in range(len(knots) - 1) if knots[k][0] <= t)
    (t0, v0), (t1, v1) = knots[i], knots[i + 1]
    def tang(k):
        if k == 0 or k == len(knots) - 1: return 0.0
        (ta, va), (tb, vb) = knots[k - 1], knots[k + 1]
        return (vb - va) / (tb - ta)
    m0, m1 = tang(i), tang(i + 1); h = t1 - t0; x = (t - t0) / h
    return v0 * (2 * x ** 3 - 3 * x ** 2 + 1) + m0 * ((x ** 3 - 2 * x ** 2 + x) * h) + v1 * (-2 * x ** 3 + 3 * x ** 2) + m1 * ((x ** 3 - x ** 2) * h)
def hermite(p0, v0, p1, v1, t0, t1, t):
    h = t1 - t0; x = (t - t0) / h
    return p0 * (2 * x ** 3 - 3 * x ** 2 + 1) + v0 * h * (x ** 3 - 2 * x ** 2 + x) + p1 * (-2 * x ** 3 + 3 * x ** 2) + v1 * h * (x ** 3 - x ** 2)

# ---------------------------------------------------------------- roteiro (s)
# inclinação do corpo (graus a partir da vertical, + = para a frente; 90 = deitado de bruços; >90 = cabeça para baixo)
PHI = globals().get("PHI", [(0.0, 0.0), (0.12, 1.0), (0.43, 32.0), (0.73, 58.0), (0.90, 88.0), (1.02, 108.0), (1.15, 104.0),
                            (1.30, 94.0), (1.6, 88.0), (2.6, 88.0)])
ARCO = [(0.0, 0.0), (0.43, -8.0), (0.73, 2.0), (1.08, 0.0), (1.30, 10.0), (1.60, 8.0), (2.0, 3.0), (2.5, 2.0)]   # coluna: - = curva para a frente, + = arqueia
CAB = [(0.0, 0.0), (0.30, 18.0), (0.55, 12.0), (0.73, 6.0), (0.85, 4.0), (1.30, 0.0), (1.7, -6.0), (2.5, -4.0)]    # pescoço: + = queixo para o peito
T_AGACHA, T_TO = 0.43, 0.73


# ---------------------------------------------------------------- braçada de peito submersa (06/10, pedido do Eduardo: "falta mexer os braços")
# Depois da entrada e de um deslize curto, 2 ciclos de 1,2 s: abre os braços -> puxa por baixo do peito (cotovelo alto) ->
# empurra até as coxas -> desliza com os braços colados -> recupera as mãos por baixo do corpo até a frente; a pernada de rã
# (calcanhar sobe, chuta para fora e para trás, fecha) acontece no fim da recuperação. Cada puxada/pernada empurra o corpo.
T_B1 = globals().get("T_B1", 1.35); T_CIC = 1.20; N_CIC = 1
def fase_bracada(t):
    if t < T_B1 or t >= T_B1 + N_CIC * T_CIC: return None
    return ((t - T_B1) % T_CIC) / T_CIC
def spline_v(knots, u):
    """Hermite C1 para tuplas (coeficientes no referencial do corpo)."""
    if u <= knots[0][0]: return knots[0][1]
    if u >= knots[-1][0]: return knots[-1][1]
    i = max(k for k in range(len(knots) - 1) if knots[k][0] <= u)
    (t0, v0), (t1, v1) = knots[i], knots[i + 1]
    def tang(k):
        if k == 0 or k == len(knots) - 1: return tuple(0.0 for _ in v0)
        (ta, va), (tb, vb) = knots[k - 1], knots[k + 1]
        return tuple((b - a) / (tb - ta) for a, b in zip(va, vb))
    m0, m1 = tang(i), tang(i + 1); h = t1 - t0; x = (u - t0) / h
    h00, h10, h01, h11 = 2 * x ** 3 - 3 * x ** 2 + 1, x ** 3 - 2 * x ** 2 + x, -2 * x ** 3 + 3 * x ** 2, x ** 3 - x ** 2
    return tuple(h00 * a + h10 * h * ma + h01 * b + h11 * h * mb for a, ma, b, mb in zip(v0, m0, v1, m1))
# mão (A = para a cabeça, B = para o lado do peito/fundo, f = para fora), relativa ao ombro
MAO_K = [(0.00, (0.40, 0.04, 0.065)), (0.14, (0.33, 0.07, 0.24)), (0.30, (0.16, 0.22, 0.21)), (0.42, (-0.08, 0.25, 0.08)),
         (0.55, (-0.37, 0.08, 0.11)), (0.68, (-0.38, 0.06, 0.10)), (0.78, (-0.18, 0.21, 0.06)), (0.88, (0.12, 0.21, 0.04)),
         (1.00, (0.40, 0.04, 0.065))]
# cotovelo (polo): alto e aberto na puxada, junto do corpo na recuperação
POLO_K = [(0.00, (-0.05, -0.18, 0.40)), (0.14, (0.00, -0.20, 0.42)), (0.30, (0.05, -0.15, 0.42)), (0.42, (-0.05, -0.10, 0.35)),
          (0.55, (-0.10, -0.10, 0.30)), (0.68, (-0.10, -0.10, 0.30)), (0.78, (-0.25, 0.10, 0.20)), (0.88, (-0.20, 0.10, 0.25)),
          (1.00, (-0.05, -0.18, 0.40))]
# palma: para o fundo -> para fora -> para trás (puxa) -> para trás/dentro (empurra) -> para a coxa -> para o peito -> para dentro -> para o fundo
PALMA_K = [(0.00, (0.0, 1.0, 0.0)), (0.14, (-0.2, 0.5, 0.85)), (0.30, (-0.85, 0.4, 0.3)), (0.42, (-0.9, 0.2, -0.3)),
           (0.55, (-0.4, -0.3, -0.85)), (0.68, (-0.2, -0.3, -0.9)), (0.78, (0.0, -1.0, -0.2)), (0.88, (0.1, -0.3, -0.95)),
           (1.00, (0.0, 1.0, 0.0))]
# tornozelo relativo à virilha (pernada de rã): reta -> calcanhar sobe -> abre e chuta -> fecha reta
PERNA_K = [(0.00, (-LEGA * 0.985, 0.0, -0.010)), (0.68, (-LEGA * 0.985, 0.0, -0.010)), (0.80, (-0.32, -0.13, 0.09)),
           (0.89, (-0.52, -0.03, 0.24)), (1.00, (-LEGA * 0.985, 0.0, -0.010))]
PF_K = [(0.00, (30.0,)), (0.68, (30.0,)), (0.78, (-15.0,)), (0.90, (-12.0,)), (1.00, (30.0,))]   # LEI: -20..+35
def empuxo_nado(u):
    a = 0.0
    if 0.14 <= u <= 0.56: a += 4.2 * math.sin(math.pi * (u - 0.14) / 0.42)      # puxada + empurrada dos braços
    if 0.86 <= u <= 1.00: a += 3.6 * math.sin(math.pi * (u - 0.86) / 0.14)      # chute da pernada
    return a
def arrasto_extra(u):
    return 1.0 + (1.6 * math.sin(math.pi * (u - 0.70) / 0.20) if 0.70 <= u <= 0.90 else 0.0)   # braços/joelhos para a frente freiam
def em_corpo(c, A, B, f): return A * c[0] + B * c[1] + f * c[2]

# ---------------------------------------------------------------- trajetória do quadril (física)
def frame_corpo(phi):
    q = Quaternion(EIXO, math.radians(-phi)); return q @ U, q @ F          # A = eixo do corpo (pé->cabeça), B = frente do peito
A_TO, _ = frame_corpo(spline(PHI, T_TO))
ank_TO = BOLA["Left"] + Quaternion(EIXO, math.radians(-30)) @ ANK_DA_BOLA
alfa = math.radians(50)                                                     # perna 50° da vertical na saída
HIP_TO = ank_TO + (F * math.sin(alfa) + U * math.cos(alfa)) * (LEGA * 0.985)
HIP_TO = Vector((O.x, O.y, 0)) + F * (HIP_TO - O).dot(F) + U * HIP_TO.z     # no plano do meio
HIP0 = O + HIP_REP
HIP_AG = O + F * (HIP_REP.dot(F) - 0.06) + U * (HIP_REP.z - 0.13)
# impulso: o quadril gira em volta da bola do pé enquanto a perna estica (o pé só solta com a perna estendida)
BOLA_M = (BOLA["Left"] + BOLA["Right"]) * 0.5
def polar(h):
    d = h - BOLA_M; return d.length, math.atan2(d.dot(F), d.z)
R_AG, AL_AG = polar(HIP_AG)
R_MAX = LEGA * 0.985 + ANK_DA_BOLA.length                 # perna estendida em linha com o pé na ponta
R_TO = globals().get("FR_TO", 0.95) * R_MAX; AL_TO = math.radians(globals().get("AL_TO", 28.0))
HIP_TO = BOLA_M + F * (R_TO * math.sin(AL_TO)) + U * (R_TO * math.cos(AL_TO)); HIP_TO = HIP_TO - L * HIP_TO.dot(L) + L * O.dot(L)
S_FIM = globals().get("S_FIM", 0.85)                # inclinação final do perfil (velocidade de saída)
def empurra(x, s_fim):
    x = max(0.0, min(1.0, x)); return (-2 * x ** 3 + 3 * x ** 2) + s_fim * (x ** 3 - x ** 2)
S_R, S_A = globals().get("S_R", 3.0), globals().get("S_A", 0.55)   # perna estica forte no fim (empurra); o corpo tomba antes
def quadril_impulso(t):
    x = (t - T_AGACHA) / (T_TO - T_AGACHA)
    r = R_AG + (R_TO - R_AG) * empurra(x, S_R); al = AL_AG + (AL_TO - AL_AG) * empurra(x, S_A)
    return BOLA_M + F * (r * math.sin(al)) + U * (r * math.cos(al)) - L * BOLA_M.dot(L) + L * O.dot(L)
VTO = (quadril_impulso(T_TO) - quadril_impulso(T_TO - 0.001)) / 0.001
SUB = 10; dt = 1.0 / (FPS * SUB)
traj = []; vels = []
pos = HIP_TO.copy(); vel = VTO.copy(); t = T_TO; entrou = None
mao_ponta = 0.36 + 0.41 + 0.16                                              # quadril -> ponta dos dedos, braços estendidos
def quadril_em(t):
    if t <= 0.10: return HIP0.copy()
    if t <= T_AGACHA: return hermite(HIP0, Vector(), HIP_AG, Vector(), 0.10, T_AGACHA, t)
    if t <= T_TO: return quadril_impulso(t)
    return None
sim = {}
k = round(T_TO * FPS)
while t < T_FIM + 1e-6:
    sim[round(t * FPS)] = (pos.copy(), vel.copy())
    for _ in range(SUB):
        A, B = frame_corpo(spline(PHI, t))
        mao_z = pos.z + A.z * mao_ponta
        # parte do corpo dentro d'água (pelo comprimento do corpo ao longo do eixo)
        if mao_z >= AGUA: sub = 0.0
        else:
            pe_z = pos.z - A.z * 0.70
            lo, hi = min(mao_z, pe_z), max(mao_z, pe_z)
            sub = max(0.0, min(1.0, (AGUA - lo) / max(hi - lo, 0.05)))
        if sub > 0 and entrou is None: entrou = t
        acc = -U * GRAV * (1.0 - 1.02 * sub)                                 # empuxo ~ peso (pulmão cheio: leve positivo)
        s = vel.length
        kd = KD * sub + 2.2 * sub * (1 - sub) * 4 * 0.25                    # respingo na entrada: arrasto extra
        uf = fase_bracada(t)
        if uf is not None: kd *= arrasto_extra(uf)
        acc -= vel * (kd * s)
        if uf is not None and sub > 0.9: acc += (A if A.dot(F) > 0 else -A) * empuxo_nado(uf)
        vel = vel + acc * dt
        if sub > 0.3:                                                        # corpo em flecha: a trajetória segue o eixo
            d = -A if A.dot(vel) < 0 else A
            d = A if A.dot(F) > 0 else d
            ax = A * (1 if A.dot(F) > 0 else -1)
            vel = vel.length * vel.normalized().slerp(ax, min(1.0, dt / 0.10 * sub))
        pos = pos + vel * dt; t += dt
def quadril(fr):
    t = fr / FPS
    q = quadril_em(t)
    if q is not None: return q
    return sim[fr][0] if fr in sim else sim[max(sim)][0]

# ---------------------------------------------------------------- pose
def por_pe(l, p):
    Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
    Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
def pf_bruto(l):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = (P(l + "ToeBase") - P(l + "Foot")); pe = pe - EIXO * pe.dot(EIXO); pe.normalize()
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe)))
for pb in G.pose.bones: pb.matrix_basis.identity()
upd(); PF0 = pf_bruto("Left"); por_pe("Left", 20.0); SINAL = 1.0 if pf_bruto("Left") - PF0 > 0 else -1.0
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
def pf(l):
    """flexão plantar real do tornozelo (graus, + = ponta para baixo; 0 = repouso). LEI: -20 <= pf <= 35"""
    return SINAL * (pf_bruto(l) - PF0)
def pe_com_pf(l, alvo):
    por_pe(l, 0.0); base = pf(l); por_pe(l, alvo - base)
def dedos_no_chao(l, p):
    if p <= 0: return
    Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 40))).to_matrix() @ Mt.to_3x3().normalized()
    Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
def pe_min_malha():
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh()
    r = {"Left": 9.0, "Right": 9.0}
    for i, v in enumerate(me.vertices):
        d = DONO[i]
        for l in r:
            if d.startswith((l + "Foot", l + "Toe")): r[l] = min(r[l], (MESH.matrix_world @ v.co).z)
    MESH.evaluated_get(dg).to_mesh_clear(); return r
ESTADO = {}; AJ = {"Left": 0.0, "Right": 0.0}; ANTES = {}
def apoiar(l, polo, dz):
    b = BOLA[l] + U * dz
    def tenta(p):
        a = b + Quaternion(EIXO, math.radians(-p)) @ ANK_DA_BOLA
        e = ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo); por_pe(l, p)
        return e < 0.002 and pf(l) >= -18.0
    if tenta(0.0): p = 0.0
    elif not tenta(35.0): return None
    else:
        lo, hi = 0.0, 35.0
        for _ in range(22):
            mid = (lo + hi) / 2
            if tenta(mid): hi = mid
            else: lo = mid
        p = hi; tenta(p)
    dedos_no_chao(l, p)
    return p
def pose(fr):
    t = fr / FPS
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    phi = spline(PHI, t); A, B = frame_corpo(phi)
    Mh = Wm("Hips"); Mh.translation = quadril(fr); setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(-phi)))
    arco = spline(ARCO, t)
    rotW("Spine1", Quaternion(EIXO, math.radians(arco * 0.5))); rotW("Spine2", Quaternion(EIXO, math.radians(arco * 0.5)))
    cab = spline(CAB, t)
    rotW("Neck", Quaternion(EIXO, math.radians(-cab * 0.5))); rotW("Head", Quaternion(EIXO, math.radians(-cab * 0.5)))
    info = {}
    # ---- pernas: bola do pé presa na quina enquanto alcança (calcanhar sobe o mínimo necessário, contínuo); depois voam juntas
    apoio = []
    for l in ("Left", "Right"):
        polo = P(l + "UpLeg") + B * 0.6 + fora(l) * 0.15
        st = ESTADO.setdefault(l, {"solto": None, "hist": []})
        if st["solto"] is None:
            p = apoiar(l, polo, AJ[l])
            if p is None:                                               # não alcança mais: o pé sai da quina
                st["solto"] = t; h = st["hist"]
                st["rel"] = h[-1][0]; st["vrel"] = (h[-1][0] - h[-2][0]) * FPS if len(h) > 1 else Vector()
                st["pf"] = h[-1][1]
            else:
                apoio.append((l, polo, p))
        if st["solto"] is not None:
            T_B = 0.22; x = min(1.0, (t - st["solto"]) / T_B)
            alvo_rel = -A * (LEGA * 0.985) - fora(l) * 0.010                     # pernas juntas, em linha com o corpo
            rel = hermite(st["rel"], st["vrel"], alvo_rel, Vector(), 0.0, T_B, x * T_B)
            polo_p = P(l + "UpLeg") + B * 0.5
            alvo_pf = st["pf"] + (30.0 - st["pf"]) * ss((t - st["solto"]) / 0.30)  # pé vai esticando até 30° (LEI: 35)
            uf = fase_bracada(t)
            if uf is not None:                                                    # pernada de rã
                rel = em_corpo(spline_v(PERNA_K, uf), A, B, fora(l)); polo_p = P(l + "UpLeg") + B * 0.5 + fora(l) * 0.35
                alvo_pf = max(-18.0, min(32.0, spline_v(PF_K, uf)[0]))
            ik2(l + "UpLeg", l + "Leg", l + "Foot", P(l + "UpLeg") + rel, polo_p)
            pe_com_pf(l, alvo_pf)
            info[l] = ("voo", round(pf(l), 1))
    if apoio:                                                           # contato na MALHA: sola/dedos encostam na borda (0..3 mm)
        for _ in range(3):
            mz = pe_min_malha()
            mexeu = False
            for l, polo, p in apoio:
                d = (O.z + 0.0015) - mz[l]
                if abs(d) > 0.0008: AJ[l] += d; mexeu = True
            if not mexeu: break
            novo = []
            for l, polo, p in apoio:
                p2 = apoiar(l, polo, AJ[l]); novo.append((l, polo, p if p2 is None else p2))
            apoio = novo
        for l, polo, p in apoio:
            st = ESTADO[l]; st["hist"].append((P(l + "Foot") - P(l + "UpLeg"), pf(l)))
            info[l] = ("apoio", round(p, 1), round(pf(l), 1))
    # ---- braços: pendurados -> para trás -> para a frente e para cima -> travados acima da cabeça (flecha)
    w_up = ss((t - T_AGACHA) / (T_TO + 0.08 - T_AGACHA))
    for l in ("Left", "Right"):
        f = fora(l)
        def alvos(S):
            baixo = S - A * 0.39 + f * 0.06 + B * 0.02
            tras = S - A * 0.24 - B * 0.31 + f * 0.10
            fr_b = S - A * 0.24 + B * 0.30 + f * 0.11
            frente = S + B * 0.40 + A * 0.06 + f * 0.05
            cima = S + A * 0.40 + f * 0.065 + B * 0.04                     # flecha em V estreito: a cabeça (23 cm) passa entre os braços
            if t < 0.12: return baixo
            if t < T_AGACHA: return baixo.lerp(tras, ss((t - 0.12) / (T_AGACHA - 0.12)))
            if t < T_TO + 0.08: return curva([tras, fr_b, frente, cima], w_up)
            uf = fase_bracada(t)
            if uf is not None: return S + em_corpo(spline_v(MAO_K, uf), A, B, f)
            return cima
        S = P(l + "Arm"); alvo = alvos(S)
        alto = max(0.0, min(1.0, (alvo - S).dot(A) / 0.35))
        rotW(l + "Shoulder", Quaternion(B, math.radians(sg(l) * 22 * alto)))      # clavícula sobe com o braço acima da cabeça
        S = P(l + "Arm"); alvo = alvos(S)
        for bn in (l + "Arm", l + "ForeArm", l + "Hand"):           # parte da pose do quadro anterior: a torção do braço não vira
            if bn in ANTES: G.pose.bones[bn].matrix_basis = ANTES[bn]
        upd()
        polo = (S - B * 0.3 + f * 0.22).lerp(S + f * 0.4 - B * 0.18 - A * 0.05, w_up)
        uf = fase_bracada(t)
        if uf is not None: polo = S + em_corpo(spline_v(POLO_K, uf), A, B, f)
        e = ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        # palma: virada para a coxa (dentro) na corrida dos braços; acima da cabeça, para o lado do peito (mão sobre mão)
        alvo_n = (-f).lerp(B, ss((t - T_TO + 0.02) / 0.16)).normalized()           # polegar à frente no balanço; vira só acima da cabeça
        if uf is not None: alvo_n = em_corpo(spline_v(PALMA_K, uf), A, B, f).normalized()
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        pal = Wm(l + "Hand").to_3x3() @ Vector((0, 0, 1))
        pal_p = (pal - ante * pal.dot(ante)); alvo_p = (alvo_n - ante * alvo_n.dot(ante))
        if pal_p.length > 0.05 and alvo_p.length > 0.05: rotW(l + "Hand", pal_p.normalized().rotation_difference(alvo_p.normalized()))
        info[l + "M"] = round(e, 3)
    upd()
    for l in ("Left", "Right"):
        for bn in (l + "Arm", l + "ForeArm", l + "Hand"): ANTES[bn] = G.pose.bones[bn].matrix_basis.copy()
    return info

# ---------------------------------------------------------------- grava
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
LOG = []; ROT = []; ENTRA = None; PROF = 0.0; QUINA = []; FORA_ANT = []; FOLGA = []
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
TZS = []
OSSOS = ["Hips", "Spine1", "Spine2", "Neck", "Head"] + [l + b for l in ("Left", "Right") for b in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")]
for fr in range(N):
    info = pose(fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    TZS.append((round(pf("Left"), 1), round(pf("Right"), 1)))
    ROT.append({b: Wm(b).to_quaternion() for b in OSSOS})
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh()
    vs = [MESH.matrix_world @ v.co for v in me.vertices]; MESH.evaluated_get(dg).to_mesh_clear()
    i_min = min(range(len(vs)), key=lambda i: vs[i].z)
    # entrada: o primeiro quadro, depois da saída, em que alguma parte que estava fora d'água volta a entrar (mãos primeiro?)
    if fr > round(T_TO * FPS) and ENTRA is None:
        fora_ag = [i for i in range(len(vs)) if vs[i].z > AGUA]
        if fr > 0 and FORA_ANT and any(vs[i].z < AGUA for i in FORA_ANT): 
            dentro = [i for i in FORA_ANT if vs[i].z < AGUA]; ENTRA = (fr, DONO[min(dentro, key=lambda i: vs[i].z)])
    FORA_ANT = [i for i in range(len(vs)) if vs[i].z > AGUA and DONO[i].startswith(("LeftHand", "RightHand", "Head", "LeftForeArm", "RightForeArm"))]
    if fr > round(T_TO * FPS): PROF = max(PROF, O.z - vs[i_min].z + 9.0)        # PROF guarda o menor vão até o fundo (com +9 de base)
    FOLGA.append(round((vs[i_min].z - O.z) * 100, 1))
    if info.get("Left", ("",))[0] == "apoio":
        pe_min = min(vs[i].z for i in range(len(vs)) if DONO[i].startswith(("LeftFoot", "LeftToe"))); QUINA.append(round((pe_min - O.z) * 1000, 1))
    hp = quadril(fr)
    LOG.append(f"{fr:2d} quadril f {((hp - O).dot(F)):+.2f} z {hp.z - AGUA:+.2f} (acima d'água)  phi {spline(PHI, fr / FPS):5.1f}  pé E {info.get('Left')}  mão {info.get('LeftM')}")
# tremor: aceleração angular quadro a quadro (graus/quadro²)
pico = []
for b in OSSOS:
    w = []
    for i in range(N - 1):
        d = ROT[i + 1][b] @ ROT[i][b].inverted(); ax, an = d.to_axis_angle(); an = an if an <= math.pi else an - 2 * math.pi
        w.append(ax * math.degrees(an))
    ac = [((w[i + 1] - w[i]).length, i + 1) for i in range(len(w) - 1)]
    m = max(ac); pico.append((round(m[0], 1), m[1], b))
pico.sort(reverse=True)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = FPS

# ---------------------------------------------------------------- referências (só Blender)
import bmesh
def caixa(nome, c0, c1, cor):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((c0[i] + (v.co[i] + 0.5) * (c1[i] - c0[i]) for i in range(3)))
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); sc.collection.objects.link(o)
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.diffuse_color = cor; me.materials.append(m)
    return o
q = O + F * BORDA_F
c0 = q - F * 1.5 - L * 1.5; c1 = q + L * 1.5
mr = bpy.data.objects.get("Margem_ref")
if mr: mr.hide_set(True); mr.hide_render = True
a0 = O - F * 1.5 - L * 1.5; a1 = O + F * 4.5 + L * 1.5
caixa("Agua_mergulho_ref", (min(a0.x, a1.x), min(a0.y, a1.y), AGUA - 0.002), (max(a0.x, a1.x), max(a0.y, a1.y), AGUA), (0.15, 0.45, 0.65, 0.35))
caixa("Fundo_ref", (min(a0.x, a1.x), min(a0.y, a1.y), O.z - 0.02), (max(a0.x, a1.x), max(a0.y, a1.y), O.z), (0.36, 0.45, 0.33, 1))   # fundo do lago = chão dos pés
ag = bpy.data.objects.get("Agua_ref")
if ag: ag.hide_set(True); ag.hide_render = True

print(NOME, N, "quadros a", FPS, "fps; borda", MARGEM, "m acima d'água; quina a", round(BORDA_F, 3), "m à frente da origem")
print("velocidade na saída: frente %.2f cima %.2f m/s; alcance %.3f, agachado %.3f/%.0f°" % (VTO.dot(F), VTO.z, R_MAX, R_AG, math.degrees(AL_AG)))
print("saída (pé solta da quina): E %.2f s  D %.2f s | entra na água no quadro %s (primeiro a tocar: %s) | mais fundo: %.2f m" % (
    ESTADO["Left"]["solto"] or -1, ESTADO["Right"]["solto"] or -1, ENTRA[0] if ENTRA else None, ENTRA[1] if ENTRA else None, PROF))
tzl = [x for par in TZS for x in par]
print("tornozelo real (+ = ponta para baixo) min %.1f max %.1f  (LEI -20..+35)" % (min(tzl), max(tzl)))
print("pé na quina (malha, mm acima da borda):", QUINA)
print("vão até o fundo depois da saída (cm, mínimo):", min(FOLGA[round(T_TO * FPS):]), "| água acima dos pés:", -MARGEM)
print("tremor (pico de aceleração angular, graus/quadro²):", pico[:6])
print("\n".join(LOG[::3]))
