# Galope RÁPIDO dos cães de rua (11/11/2026, perseguição de pipas). Rig do kit "3D Stylized Animated Dogs Kit" (o mesmo dos
# cães do jogo: DEF-* do Rigify, ossos partidos em dois — thigh/thigh.001 etc. — tratados como um segmento só).
# Método do galope do gato APROVADO em 28/10 (tools/gato/correr_APROVADA_fonte.py): galope ROTATÓRIO (cães e gatos;
# Hildebrand 1977, Biancardi & Minetti 2012): ordem TE, TD, FD, FE; voo "reunido" depois da FE (traseiras passam por baixo
# do corpo, coluna fletida, frente alta) e voo "estendido" entre a TD e a FD (coluna esticada, frente descendo).
# Velocidade ALVO 8 m/s no clipe a 1x (o jogo hoje toca o galope do kit a até 3,8x e o pé escorrega). Passo:
#   frequência da passada ~ 4,5 M^-0,14 Hz (Heglund & Taylor 1988, velocidade máxima) -> T quadros a 60 q/s;
#   passada S = V*T/60; apoio de cada pata = nF/nH quadros (curso no apoio = V*n/60).
# No apoio a almofada fica PARADA no mundo (no clipe "no lugar" ela recua exatamente V/60 por quadro).
# MALHA: a pele do kit só aguenta os ângulos de junta que o próprio kit usa (fora disso estica 6-10x no sovaco/punho).
# Por isso TODA junta (relativa ao tronco) fica dentro do ENVELOPE medido nas animações do próprio kit desta raça.
# Uso:  g = {"RACA_": "cur"}; exec(open(ARQ, encoding="utf-8").read(), g); g["gerar"]("cao_cur_galope_8ms")
import bpy, math
from mathutils import Vector, Matrix, Quaternion

RACA = globals().get("RACA_", "cur")
arm = bpy.data.objects[RACA + "_gamerig"]
MALHA = [c for c in arm.children if c.type == 'MESH'][0]
sc = bpy.context.scene
V = globals().get("V_", 8.0)
FPS = 120     # 120 q/s: a 8 m/s a pata anda 6,7 cm por quadro; o apoio curto (25–40 ms) precisa desta resolução
#  T: quadros por passada a 120 q/s;  nF/nH: quadros de apoio;  PA/FA: amplitude (graus) da arfagem do tronco / flexão da coluna
CFG = {
    "cur":       dict(T=40, nF=3, nH=3, PA=6, FA=9, YF=0.06, YT=0.04),
    "german":    dict(T=42, nF=5, nH=4, PA=6,  FA=9, YF=0.06, YT=0.04),
    "pug":       dict(T=36, nF=2, nH=3, PA=6,  FA=8, YF=0.06, YT=0.04),
    "chihuahua": dict(T=30, nF=2, nH=2, PA=6,  FA=8, YF=0.06, YT=0.04),
    "corgi":     dict(T=38, nF=2, nH=2, PA=6,  FA=8, YF=0.06, YT=0.04),
}
C = dict(CFG[RACA]); C.update(globals().get("AJUSTE_", {}))
T = C["T"]; S = V * T / FPS; U = V / FPS
D = {"F": C["nF"] / T, "T": C["nH"] / T}
FASE = {"TE": 0.0, "TD": round(0.10 * T) / T, "FD": round(0.40 * T) / T, "FE": round(0.50 * T) / T}
X = Vector((1, 0, 0)); Y = Vector((0, 1, 0)); Z = Vector((0, 0, 1)); FRENTE = Vector((0, -1, 0))
PB = arm.pose.bones; BB = arm.data.bones
REST = {b.name: b.matrix_local.copy() for b in BB}; COMP = {b.name: b.length for b in BB}
H0 = lambda n: REST[n].translation.copy()
T0 = lambda n: (REST[n] @ Vector((0, COMP[n], 0, 1))).to_3d()
LADO = {"E": "L", "D": "R"}
def cad(l):   # cadeias (pares de ossos partidos) por perna: (cima, meio, metapodio, dedos, escapula)
    s = LADO[l]
    return {"F": (("DEF-front_thigh.%s" % s, "DEF-front_thigh.%s.001" % s), ("DEF-front_shin.%s" % s, "DEF-front_shin.%s.001" % s),
                  ("DEF-front_foot.%s" % s, "DEF-front_foot.%s.001" % s), "DEF-front_toe.%s" % s, "DEF-shoulder.%s" % s),
            "T": (("DEF-thigh.%s" % s, "DEF-thigh.%s.001" % s), ("DEF-shin.%s" % s, "DEF-shin.%s.001" % s),
                  ("DEF-foot.%s" % s, "DEF-foot.%s.001" % s), "DEF-toe.%s" % s, None)}
def segl(par): return sum(COMP[n] for n in par)
ALT = {"F": H0("DEF-front_thigh.L").z, "T": H0("DEF-thigh.L").z}      # altura do ombro / quadril (m)
CURSO = {k: S * D[k] for k in "FT"}
Z0 = {"F": H0("DEF-front_toe.L").z, "T": H0("DEF-toe.L").z}            # altura da junta da almofada no repouso
ESPINHA = ["DEF-spine.004", "DEF-spine.005", "DEF-spine.006", "DEF-spine.007", "DEF-spine.008"]
PESCOCO = ["DEF-spine.009", "DEF-spine.010"]; CABECA = "DEF-spine.011"
RABO = ["DEF-spine.003", "DEF-spine.002", "DEF-spine.001", "DEF-spine"]   # da base para a ponta (cada osso aponta para a base)
ORELHAS = {s: [b.name for b in BB if b.name.startswith("DEF-ear.%s" % s)] for s in "LR"}
TRONCO = {"F": "DEF-spine.008", "T": "DEF-spine.004"}

def ss(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
def upd(): bpy.context.view_layer.update()
def phi(v): return math.degrees(math.atan2(-v.y, -v.z))          # 0 = para baixo, +90 = para a frente (−Y)
def dirp(a): a = math.radians(a); return Vector((0, -math.sin(a), -math.cos(a)))
def apontar(nome, cab, alvo):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def por_segmento(par, a, b):
    """ossos partidos (dois ossos colineares no repouso) de a até b, cada um com o seu comprimento"""
    d = (b - a).normalized(); p = a.copy()
    for n in par:
        PB[n].matrix = apontar(n, p, p + d); upd(); p = p + d * COMP[n]
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h, d.length > a + b
def rot_em(M, centro, q):
    return Matrix.Translation(centro) @ q.to_matrix().to_4x4() @ Matrix.Translation(-centro) @ M
def zerar():
    for pb in PB:
        pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
    upd()
def dir_tronco(k): n = TRONCO[k]; return PB[n].tail - PB[n].head
PHI_TR0 = {k: phi(T0(TRONCO[k]) - H0(TRONCO[k])) for k in "FT"}
def base_tronco(k): return phi(dir_tronco(k)) - PHI_TR0[k]
def juntas_abs(J):   # J = [raiz, joelho, meio, bola, ponta] -> ângulos absolutos dos 4 segmentos
    return [phi(J[i + 1] - J[i]) for i in range(4)]
def rel(ph, base):    # (j1 relativo ao tronco, j2, j3, j4 = ângulo de cada junta)
    return [ph[0] - base, ph[1] - ph[0], ph[2] - ph[1], ph[3] - ph[2]]
def de_rel(j, base):
    return [j[0] + base, j[0] + base + j[1], j[0] + base + j[1] + j[2], j[0] + base + j[1] + j[2] + j[3]]
def norm180(a): return (a + 180) % 360 - 180

# ------------------------------------------------------------------ envelope de juntas do próprio kit (malha aguenta)
def _juntas_pose(l, k):
    c = cad(l)[k]
    J = [PB[c[0][0]].head, PB[c[1][0]].head, PB[c[2][0]].head, PB[c[3]].head, PB[c[3]].tail]
    return [norm180(v) for v in rel(juntas_abs(J), base_tronco(k))]
def _envelope():
    ac0 = arm.animation_data.action if arm.animation_data else None
    zerar(); rest = {k: _juntas_pose("E", k) for k in "FT"}
    env = {k: [[999, -999] for _ in range(4)] for k in "FT"}
    for a in bpy.data.actions:
        if not a.name.startswith(arm.name + "|") or not any(t in a.name for t in globals().get("ENV_ACOES_", ("Running", "Walking"))): continue
        arm.animation_data.action = a
        f0, f1 = map(int, a.frame_range)
        for f in range(f0, f1 + 1):
            sc.frame_set(f); upd()
            for l in "ED":
                for k in "FT":
                    for i, v in enumerate(_juntas_pose(l, k)):
                        env[k][i][0] = min(env[k][i][0], v); env[k][i][1] = max(env[k][i][1], v)
    arm.animation_data.action = None; zerar()
    return rest, env
J_REST, ENV = _envelope()
# limites extras medidos na malha (11/11): jarrete além de ~120° amassa a frente do jarrete (o próprio kit chega a 6x ali)
# limites anatômicos/da malha relativos ao repouso de cada raça: carpo estende no máx. 25° além do repouso; jarrete fecha no
# máx. 35° além do repouso (amassa a frente do jarrete); joelho fecha no máx. 54° além do repouso; cotovelo nunca abre além
# de 166° internos (F2 >= 14)
for k_, i_, lo_, hi_ in globals().get("LIM_EXTRA_", (("T", 2, None, J_REST["T"][2] + 35.0), ("F", 2, None, min(J_REST["F"][2] + 25.0, 18.0)),
                                                     ("T", 1, max(J_REST["T"][1] - 54.0, -134.0), None), ("F", 1, 16.0, None))):
    if lo_ is not None: ENV[k_][i_][0] = max(ENV[k_][i_][0], lo_)
    if hi_ is not None: ENV[k_][i_][1] = min(ENV[k_][i_][1], hi_)
    if ENV[k_][i_][0] > ENV[k_][i_][1] - 2 * 2.0: ENV[k_][i_][0] = ENV[k_][i_][1] - 2 * 2.0 - 1
MARG = globals().get("MARG_", 2.0)
PESO = {"F": (0.2, 1.0, 1.5, 0.3), "T": (0.2, 1.0, 1.5, 0.3)}   # cotovelo/joelho e carpo/jarrete pesam mais
def dentro(j, k, marg=MARG):
    v = 0.0
    for i in range(3):     # dedos (j4) livres: ficam no ângulo do repouso
        lo, hi = ENV[k][i][0] + marg, ENV[k][i][1] - marg
        if j[i] < lo: v += lo - j[i]
        elif j[i] > hi: v += j[i] - hi
    return v
def prender(j, k, marg=MARG):
    return [max(ENV[k][i][0] + marg, min(ENV[k][i][1] - marg, j[i])) if i < 3 else j[i] for i in range(4)]

# ------------------------------------------------------------------ tronco: arfagem + flexão da coluna + sobe-e-desce
def espinha(fase):
    P = C["PA"] * math.cos(2 * math.pi * (fase - 0.45))          # + = frente desce (pouso das dianteiras); − no voo reunido
    F = C["FA"] * math.cos(2 * math.pi * (fase - 0.88))          # + = coluna arqueada (voo reunido); − esticada (voo estendido)
    if F < 0: F *= 0.5
    L = ALT["T"]
    # dois quiques por passada: baixo no meio do apoio das traseiras (~0,1) e das dianteiras (~0,5); alto nos dois voos (0,3 e 0,8)
    dz = L * (-0.015 + 0.04 * math.cos(4 * math.pi * (fase - 0.30)) + 0.015 * math.cos(2 * math.pi * (fase - 0.80)))
    ang = [P - 0.6 * F, P - 0.3 * F, P, P + 0.3 * F, P + 0.6 * F]  # + = frente do segmento desce
    meio = H0("DEF-spine.006") + Vector((0, 0, dz))
    pos = {}; rot = {}
    for n, a in zip(ESPINHA, ang): rot[n] = Quaternion(X, math.radians(a))
    p = meio
    for n in ESPINHA[2:]:
        pos[n] = p; p = p + rot[n] @ (T0(n) - H0(n))
    p = meio
    for n in reversed(ESPINHA[:2]):
        p = p - rot[n] @ (T0(n) - H0(n)); pos[n] = p
    for n in ESPINHA:
        M = (rot[n].to_matrix() @ REST[n].to_3x3()).to_4x4(); M.translation = pos[n]; PB[n].matrix = M; upd()
    return F, ang

# ------------------------------------------------------------------ pernas
# balanço por ÂNGULOS DE JUNTA (Fischer & Lilje, "Dogs in Motion", 2011): dianteira sai atrás, dobra o cotovelo (antebraço
# vem para a frente) e estica à frente antes do pouso; traseira sai esticada para trás (voo estendido), dobra joelho e jarrete
# e passa por baixo da barriga no voo reunido, esticando à frente antes do pouso. Pontas = poses EXATAS do apoio.
# Chaves = deltas sobre o repouso (j1 relativo ao tronco), presos ao envelope do kit.
CHAVES = {"F": [(0.25, (-15, 45, -15, 10)), (0.55, (10, 35, -5, 0)), (0.78, (25, 20, 10, -10))],
          "T": [(0.20, (-30, 20, -20, -20)), (0.45, (-5, -45, 50, 10)), (0.65, (12, -40, 40, 10)), (0.85, (18, -10, 5, 0))]}
CHAVES.update(globals().get("CHAVES_", {}))
LAT = {"F": 0.0, "T": globals().get("LAT_T_", 0.02)}
def herm(knots, s):
    for i in range(len(knots) - 1):
        if knots[i][0] <= s <= knots[i + 1][0]: break
    (s0, v0, t0), (s1, v1, t1) = knots[i], knots[i + 1]
    def tg(j):
        if knots[j][2] is not None: return knots[j][2]
        return (knots[j + 1][1] - knots[j - 1][1]) / (knots[j + 1][0] - knots[j - 1][0])
    m0, m1 = tg(i), tg(i + 1); h = s1 - s0; x = (s - s0) / h
    return v0 * (2*x**3 - 3*x**2 + 1) + m0 * h * (x**3 - 2*x**2 + x) + v1 * (-2*x**3 + 3*x**2) + m1 * h * (x**3 - x**2)

# ------------------------------------------------------------------ balanço do PRÓPRIO galope do kit (malha garantida)
# A trajetória das juntas no ar é a do "Running" do kit desta raça (o artista do kit já acertou a pele nela), esticada no
# tempo do nosso balanço e emendada às poses EXATAS de saída/pouso do nosso apoio (correção que some no 1º/último terço).
def _acao_corrida():
    nomes = [a.name for a in bpy.data.actions if a.name.startswith(arm.name + "|")]
    for t in globals().get("CORRIDA_", ("Running",)):
        for n in nomes:
            if t in n: return bpy.data.actions[n]
    return None
def _modelo_balanco():
    a = _acao_corrida()
    if a is None: return None
    arm.animation_data.action = a
    f0, f1 = map(int, a.frame_range); N = f1 - f0           # último quadro = primeiro (ciclo fechado)
    zs = {k: [] for k in "FT"}; js = {k: [] for k in "FT"}
    for f in range(f0, f0 + N):
        sc.frame_set(f); upd()
        for k in "FT":
            c = cad("E")[k]; zs[k].append(PB[c[3]].head.z); js[k].append(_juntas_pose("E", k))
    arm.animation_data.action = None; zerar()
    out = {}
    for k in "FT":
        z = zs[k]; zmin = min(z); chao = [i for i in range(N) if z[i] < zmin + 0.008]
        # apoio = maior trecho cíclico com a pata embaixo; balanço = do último quadro dele até o primeiro do próximo
        sai = max(chao, key=lambda i: (z[(i + 1) % N] >= zmin + 0.008, i))
        pousa = min((i for i in chao if z[(i - 1) % N] >= zmin + 0.008), default=chao[0])
        dur = (pousa - sai) % N
        out[k] = [js[k][(sai + i) % N] for i in range(dur + 1)]
        if len(out[k]) < 6: del out[k]          # modelo inválido para esta perna (o kit não pisa): usa as chaves
    return out
MODELO = _modelo_balanco()
def modelo(k, s):
    seq = MODELO[k]; x = s * (len(seq) - 1); i = min(int(x), len(seq) - 2); t = x - i
    p0, p1, p2, p3 = seq[max(0, i - 1)], seq[i], seq[i + 1], seq[min(len(seq) - 1, i + 2)]
    return [0.5 * ((2 * p1[q]) + (-p0[q] + p2[q]) * t + (2 * p0[q] - 5 * p1[q] + 4 * p2[q] - p3[q]) * t * t
                   + (-p0[q] + 3 * p1[q] - 3 * p2[q] + p3[q]) * t ** 3) for q in range(4)]

# ------------------------------------------------------------------ pele de cada perna (medida na malha durante a geração)
def _arestas_pernas():
    V0 = [v.co.copy() for v in MALHA.data.vertices]
    out = {}
    for l in "ED":
        s_ = LADO[l]
        pref = {"F": ("DEF-front_thigh", "DEF-front_shin", "DEF-front_foot", "DEF-front_toe", "DEF-f_", "DEF-breast"),
                "T": ("DEF-thigh", "DEF-shin", "DEF-foot", "DEF-toe", "DEF-r_", "DEF-pelvis")}
        for k in "FT":
            ok = lambda n: n.startswith(pref[k]) and (n.endswith("." + s_) or ("." + s_ + ".") in n)
            out[k + l] = [(e.vertices[0], e.vertices[1], (V0[e.vertices[0]] - V0[e.vertices[1]]).length) for e in MALHA.data.edges
                          if (ok(_DOM[e.vertices[0]]) or ok(_DOM[e.vertices[1]])) and (V0[e.vertices[0]] - V0[e.vertices[1]]).length > 1e-6]
    return out
def razao_perna(perna):
    dg = bpy.context.evaluated_depsgraph_get(); ev = MALHA.evaluated_get(dg); me = ev.to_mesh(); vs = me.vertices
    m = 1.0
    for a, b, l0 in ARESTAS[perna]:
        r = (vs[a].co - vs[b].co).length / l0
        if r > m: m = r
        elif r > 1e-6 and 1.0 / r > m: m = 1.0 / r
    ev.to_mesh_clear(); return m
LIM_PELE = {"F": globals().get("LIM_PELE_F_", 3.6), "T": globals().get("LIM_PELE_T_", 6.0)}
BASE_PELE = {}
PREV_D = {}
ESCOLHA = {}   # (quadro, perna) -> desvio de psi escolhido no apoio (guardado da 1ª medição)
APOIO_J = {}   # (perna, quadro do apoio 0..n) -> juntas relativas da pose de apoio
ZCORR = {}     # (quadro, perna) -> correção de altura (m) achada pela malha
PELE = {}      # (quadro, perna) -> razão máx. das arestas da perna escolhida
VIOL = {}      # (quadro, perna) -> graus fora do envelope (diagnóstico)

def pernas(fase, f):
    info = {}
    for l in "ED":
        for k in "FT":
            perna = k + l; c = cad(l)[k]; nome_dedo = c[3]
            p = (fase - FASE[perna]) % 1
            Dk = D[k]; Ck = CURSO[k]; nf = round(Dk * T)
            apoio = p <= Dk + 1e-9
            a, b, m = segl(c[0]), segl(c[1]), segl(c[2])
            yc = H0(c[0][0]).y + (C.get("YF", -0.06) * ALT["F"] if k == "F" else C.get("YT", -0.03) * ALT["T"])
            base = base_tronco(k)
            dobra = Vector((0, 1, 0)) if k == "F" else FRENTE
            # escápula acompanha a perna (no apoio pela posição da pata, no ar pelo ângulo do braço)
            if k == "F":
                if apoio: sw = max(-1.3, min(1.3, (2 * min(1.0, p / Dk) - 1)))
                else: sw = -1.3 * math.cos(math.pi * (p - Dk) / (1 - Dk))
                Mt = PB["DEF-spine.008"].matrix @ REST["DEF-spine.008"].inverted()
                Me = Mt @ REST[c[4]]; topo = Me.translation.copy()
                PB[c[4]].matrix = rot_em(Me, topo, Quaternion(X, math.radians(C.get("ESC", 0)) * sw)); upd()
                Ms = PB[c[4]].matrix @ REST[c[4]].inverted()
                raiz = (Ms @ H0(c[0][0]).to_4d()).to_3d()
            else:
                raiz = PB[c[0][0]].head.copy()
            v = 0.0
            if apoio:
                s_ = min(1.0, p / Dk)
                bola = Vector((H0(nome_dedo).x, yc - Ck / 2 + Ck * s_, Z0[k] + ZCORR.get((f, perna), 0.0)))
                ponta_dir = REST[nome_dedo].to_3x3() @ Vector((0, 1, 0))       # dedos deitados no chão
                psi0 = J_REST[k][0] + J_REST[k][1] + J_REST[k][2] + base     # metapódio na inclinação do repouso
                # entre as soluções dentro do envelope, a MAIS PRÓXIMA DO REPOUSO (pele sem esticar nem amassar)
                melhor = None; menos = None; validos = []
                for dk in range(-120, 121, 2):
                    psi = psi0 + dk; mt = bola - dirp(psi) * m
                    if (mt - raiz).length > a + b - 0.001: continue
                    jo_, _ = dois_ossos(raiz, mt, a, b, dobra)
                    j = rel(juntas_abs([raiz, jo_, mt, bola, bola + ponta_dir]), base)
                    vv = dentro(j, k)
                    if vv == 0: validos.append((sum(PESO[k][q] * (j[q] - J_REST[k][q]) ** 2 for q in range(4)), dk, mt, jo_))
                    elif menos is None or vv < menos[0]: menos = (vv, mt, jo_)
                if validos:
                    validos.sort(key=lambda x: x[0])
                    if (f, perna) in ESCOLHA:
                        dk_ = ESCOLHA[(f, perna)]; c_ = min(validos, key=lambda x: abs(x[1] - dk_)); melhor = (c_[2], c_[3])
                    elif globals().get("MEDIR_PELE_", True):
                        pior = None
                        for cand in validos[:24]:
                            por_segmento(c[0], raiz, cand[3]); por_segmento(c[1], cand[3], cand[2]); por_segmento(c[2], cand[2], bola)
                            PB[nome_dedo].matrix = apontar(nome_dedo, bola, bola + ponta_dir); upd()
                            rz = razao_perna(perna)
                            if rz <= LIM_PELE[k]: pior = (rz, cand); break
                            if pior is None or rz < pior[0]: pior = (rz, cand)
                        ESCOLHA[(f, perna)] = pior[1][1]; melhor = (pior[1][2], pior[1][3]); PELE[(f, perna)] = round(pior[0], 2)
                    else:
                        melhor = (validos[0][2], validos[0][3])
                if melhor is None:
                    if menos is None:    # nem alcança: estica o que der (a cadeia nunca se desmonta; o conferidor mede)
                        mt = bola - dirp(psi0) * m; mt = raiz + (mt - raiz).normalized() * (a + b - 0.001); bola = mt + dirp(psi0) * m
                        menos = (99.0, mt, dois_ossos(raiz, mt, a, b, dobra)[0])
                    v = menos[0]; melhor = (menos[1], menos[2])
                meio, joelho = melhor
            else:
                sw_ = (p - Dk) / (1 - Dk)
                if all((perna, q) in APOIO_J for q in range(nf + 1)):
                    jl, jl0 = APOIO_J[(perna, nf)], APOIO_J[(perna, max(0, nf - 1))]
                    jt, jt1 = APOIO_J[(perna, 0)], APOIO_J[(perna, min(nf, 1))]
                else:
                    jl = jl0 = jt = jt1 = J_REST[k]
                ds = (1.0 / T) / (1 - Dk)
                jj = []
                if MODELO and k in MODELO and not globals().get("SEM_MODELO_"):
                    m0, m1, mk = modelo(k, 0.0), modelo(k, 1.0), modelo(k, sw_)
                    w0 = 1 - ss(sw_ / 0.4); w1 = ss((sw_ - C.get('W1', 0.85)) / (1 - C.get('W1', 0.85)))
                    jj = [mk[q] + (jl[q] - m0[q]) * w0 + (jt[q] - m1[q]) * w1 for q in range(4)]
                    # continuidade de velocidade na saída e no pouso: a perna segue girando como no apoio e freia suave
                    # (sem tranco de um quadro para o outro). v em graus por unidade de s.
                    for q in range(3):
                        vl_ = (jl[q] - jl0[q]) / ds; vt_ = (jt1[q] - jt[q]) / ds
                        vm0 = (modelo(k, min(1.0, ds))[q] - m0[q]) / ds; vm1 = (m1[q] - modelo(k, max(0.0, 1 - ds))[q]) / ds
                        if sw_ < 0.3: jj[q] += (vl_ - vm0) * sw_ * (1 - sw_ / 0.3) ** 2
                        if sw_ > 0.7: jj[q] += (vt_ - vm1) * -(1 - sw_) * (1 - (1 - sw_) / 0.3) ** 2
                else:
                    for q in range(4):
                        vl = max(-200, min(200, (jl[q] - jl0[q]) / ds * 0.3)); vt = max(-200, min(200, (jt1[q] - jt[q]) / ds * 0.3))
                        kn = [(0.0, jl[q], vl)] + [(sk, J_REST[k][q] + dv[q], None) for sk, dv in CHAVES[k]] + [(1.0, jt[q], vt)]
                        jj.append(herm(kn, sw_))
                jj = prender(jj, k)
                # folga do chão: dobra mais (dentro do envelope) até a pata passar acima da curva mínima
                zmin = Z0[k] + max(0.003 if 0 < sw_ < 1 else 0.0, C.get("FOLGA", 0.08) * ALT[k] * math.sin(math.pi * sw_) ** C.get("FOLGA_EXP", 0.5))
                Lp = COMP[nome_dedo]
                # dobra extra d (graus; negativo = dobra MENOS que o modelo): candidatos pela ordem |d|; fica o 1º que
                # (1) passa acima da folga do chão e (2) não estica/amassa a pele da perna além do limite (medido na malha)
                def pose_d(d):
                    j_ = list(jj)
                    if k == "F": j_[1] += 0.8 * d; j_[2] -= 0.3 * d; j_[0] -= max(0.0, d - 40) * 0.5
                    else:        j_[1] -= 0.6 * d; j_[2] += 0.6 * d; j_[0] += max(0.0, d - 40) * 0.5
                    j_ = prender(j_, k); ph = de_rel(j_, base)
                    jo = raiz + dirp(ph[0]) * a; me_ = jo + dirp(ph[1]) * b; bo = me_ + dirp(ph[2]) * m
                    return j_, ph, jo, me_, bo, min(bo.z, (bo + dirp(ph[3]) * Lp).z + 0.004)
                # continuidade: parte da dobra do quadro anterior (sem saltos entre quadros), no máx. 10° de mudança por quadro
                dprev = PREV_D[perna][1] if perna in PREV_D and PREV_D[perna][0] == (f - 1) % T else 0.0
                cands = sorted(range(0 if k == "F" else -40, 121, 2), key=lambda d: (abs(d - dprev), d))
                chave = (f, perna, "ar")
                if chave in ESCOLHA: escolhido = pose_d(ESCOLHA[chave])
                else:
                    claros = []; alto = None
                    for d in cands:
                        r_ = pose_d(d)
                        if alto is None or r_[5] > alto[1][5]: alto = (d, r_)
                        if r_[5] >= zmin: claros.append((d, r_))
                    escolhido = None
                    perto = [x for x in claros if abs(x[0] - dprev) <= 10.0]
                    if perto: claros = perto            # só muda mais de 10°/quadro se perto não houver folga
                    if claros and globals().get("MEDIR_PELE_", True):
                        mel = None
                        for d, r_ in claros[:12]:
                            por_segmento(c[0], raiz, r_[2]); por_segmento(c[1], r_[2], r_[3]); por_segmento(c[2], r_[3], r_[4])
                            PB[nome_dedo].matrix = apontar(nome_dedo, r_[4], r_[4] + dirp(r_[1][3])); upd()
                            rz = razao_perna(perna)
                            if mel is None or rz < mel[0] - 1e-3: mel = (rz, d, r_)
                            if rz <= LIM_PELE[k]: break
                        ESCOLHA[chave] = mel[1]; PELE[chave] = round(mel[0], 2); escolhido = mel[2]
                    elif claros: ESCOLHA[chave] = claros[0][0]; escolhido = claros[0][1]
                    else: ESCOLHA[chave] = alto[0]; escolhido = alto[1]
                j_, ph, joelho, meio, bola, _ = escolhido
                PREV_D[perna] = (f, ESCOLHA.get(chave, 0.0))
                lat = LAT[k] * math.sin(math.pi * sw_) * (1 if l == "E" else -1)
                joelho.x += lat * 0.3; meio.x += lat * 0.8; bola.x += lat
                ponta_dir = dirp(ph[3]); v = dentro(j_, k, 0)
            por_segmento(c[0], raiz, joelho); por_segmento(c[1], joelho, meio); por_segmento(c[2], meio, bola)
            PB[nome_dedo].matrix = apontar(nome_dedo, bola, bola + ponta_dir); upd()
            if apoio:
                APOIO_J[(perna, int(round(p * T)))] = rel(juntas_abs([raiz, joelho, meio, bola, bola + ponta_dir]), base)
            if v > 0: VIOL[(f, perna)] = round(v, 1)
            info[perna] = dict(apoio=apoio, p=p)
    return info

# ------------------------------------------------------------------ cabeça, orelhas, rabo
def cabeca_rabo(fase, ang, extra_cabeca=0.0):
    incl = ang[-1]
    aceno = 3.0 * math.sin(2 * math.pi * (fase - 0.15))
    alvo = -incl * 0.75 + aceno + extra_cabeca           # a cabeça compensa a arfagem do peito (olhar firme) e acena
    for n in PESCOCO + [CABECA]:
        M_pai = PB[BB[n].parent.name].matrix @ REST[BB[n].parent.name].inverted()
        Mh = M_pai @ REST[n]; cab = Mh.translation.copy()
        PB[n].matrix = rot_em(Mh, cab, Quaternion(X, math.radians(alvo / 3.0))); upd()
    Mh = PB[CABECA].matrix @ REST[CABECA].inverted()
    for s, lado in (("L", 1), ("R", -1)):
        if not ORELHAS[s]: continue
        piv = H0("DEF-ear.%s" % s)
        q = Quaternion(X, math.radians(-12 - 5 * math.sin(2 * math.pi * (fase - 0.35)))) @ Quaternion(Y, math.radians(lado * 4))
        for n in ORELHAS[s]:
            PB[n].matrix = Mh @ rot_em(REST[n], piv, q); upd()
    Mp = PB["DEF-spine.004"].matrix @ REST["DEF-spine.004"].inverted()
    acum = Matrix.Identity(4)
    for i, n in enumerate(RABO):
        base = T0(n)
        a = -8 - 4 * math.cos(2 * math.pi * (fase - 0.88)) * (1 if i < 2 else -0.5)
        lat = 5 * math.sin(2 * math.pi * fase - 0.7 * i)
        q = Quaternion(X, math.radians(a)) @ Quaternion(Z, math.radians(lat))
        acum = acum @ rot_em(Matrix.Identity(4), base, q)
        PB[n].matrix = Mp @ acum @ REST[n]; upd()

def posar(fase, f, extra_cabeca=0.0):
    zerar()
    F, ang = espinha(fase)
    info = pernas(fase, f)
    cabeca_rabo(fase, ang, extra_cabeca)
    return info

# ------------------------------------------------------------------ malha: patas
def _dom(v):
    return MALHA.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
_DOM = [_dom(v) for v in MALHA.data.vertices]
ARESTAS = None
def _patas():
    out = {}
    for l in "ED":
        s = LADO[l]
        out["F" + l] = [i for i, n in enumerate(_DOM) if n.endswith("." + s) and (n.startswith(("DEF-front_toe", "DEF-f_")) or n == "DEF-front_foot.%s.001" % s)]
        out["T" + l] = [i for i, n in enumerate(_DOM) if n.endswith("." + s) and (n.startswith(("DEF-toe", "DEF-r_")) or n == "DEF-foot.%s.001" % s)]
    return out
PATAS = _patas()
def malha_mundo():
    dg = bpy.context.evaluated_depsgraph_get(); ev = MALHA.evaluated_get(dg); me = ev.to_mesh()
    W = MALHA.matrix_world; co = [W @ v.co for v in me.vertices]; ev.to_mesh_clear(); return co

# ------------------------------------------------------------------ gerar a ação
def gerar(nome, ciclos=1, extra=None, corrigir=2):
    """extra = (chave(f, fase, quadro), cabeca(f, fase)->graus): boca/pipa por quadro"""
    global ZCORR
    global ARESTAS
    if ARESTAS is None:
        ARESTAS = _arestas_pernas()
        # limite da pele = o pior que o PRÓPRIO galope do kit (o que está no jogo hoje) faz nesta raça, +10%
        a_ = _acao_corrida()
        if a_ is not None:
            arm.animation_data.action = a_; f0_, f1_ = map(int, a_.frame_range); base_ = {"F": 1.0, "T": 1.0}
            for f_ in range(f0_, f1_ + 1):
                sc.frame_set(f_); upd()
                for p_ in ("FE", "FD", "TE", "TD"): base_[p_[0]] = max(base_[p_[0]], razao_perna(p_))
            arm.animation_data.action = None; zerar()
            BASE_PELE.update(base_)
            for k_ in "FT": LIM_PELE[k_] = max(3.0, base_[k_] * 1.1)
    ZCORR.clear(); APOIO_J.clear(); VIOL.clear(); ESCOLHA.clear(); PELE.clear(); PREV_D.clear()
    for f in range(T): posar(f / T, f)          # colhe as poses de apoio (pontas do balanço)
    for f in range(T): posar(f / T, f)
    for it in range(corrigir):                  # altura de cada pata apoiada acertada pela MALHA (chão z = 0)
        for f in range(T):
            info = posar(f / T, f)
            co = malha_mundo()
            for perna, d in info.items():
                if d["apoio"]:
                    ZCORR[(f, perna)] = ZCORR.get((f, perna), 0.0) - min(co[i].z for i in PATAS[perna])
        for f in range(T): posar(f / T, f)
    VIOL.clear()
    for k_ in [k_ for k_ in ESCOLHA if len(k_) == 3]: del ESCOLHA[k_]; PELE.pop(k_, None)   # balanço medido de novo na pose final
    for f in range(T): posar(f / T, f)
    N = T * ciclos
    ac = bpy.data.actions.get(nome)
    if ac: bpy.data.actions.remove(ac)
    ac = bpy.data.actions.new(nome); arm.animation_data_create(); arm.animation_data.action = ac
    for f in range(N + 1):
        fase = (f % T) / T
        posar(fase, f % T, (extra[1](f % N, fase) if extra else 0.0))
        if extra: extra[0](f % N, fase, f)
        for pb in PB:
            pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = N - 1; ac.use_cyclic = True
    sc.render.fps = FPS
    return dict(acao=nome, T=T, quadros=N, fps=FPS, passada_m=round(S, 3), freq_hz=round(FPS / T, 2), v_ms=round(S * FPS / T, 3),
                apoio_ms={"F": round(C["nF"] / FPS * 1000), "T": round(C["nH"] / FPS * 1000)},
                curso_m={k: round(v, 3) for k, v in CURSO.items()}, fases=FASE,
                fora_do_envelope=dict(sorted(((f"{k[0]}{k[1]}", v) for k, v in VIOL.items()))),
                envelope={k: [[round(a), round(b)] for a, b in v] for k, v in ENV.items()},
                pele_kit_galope=dict((k, round(v, 2)) for k, v in BASE_PELE.items()), pele_limite=dict((k, round(v, 2)) for k, v in LIM_PELE.items()),
                pele_acima_do_limite={f"{k[0]}{k[1]}{k[2] if len(k) > 2 else ''}": v for k, v in PELE.items() if v > LIM_PELE[k[1][0]]},
                modelo_balanco_quadros={k: len(v) for k, v in (MODELO or {}).items()})
