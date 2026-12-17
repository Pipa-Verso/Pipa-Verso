# 2B-reu-animacao (11/11/2026) — GERADOR da animação do RÉU no avatar do jogador (Genies + AvatarJogo).
# Pedido do Eduardo: pipa presa no fio; "jogar réu": a linha sai do bolso com uma pedra na ponta, gira no ar e é arremessada
# no fio; depois o jogador puxa até soltar a pipa.
# Fases (linha do tempo mestra, 30 fps):
#   PEGAR      q0–60   mão esquerda tira a meada do bolso esquerdo; a direita pega a linha 4 cm acima da pedra, leva para o
#              lado, solta a linha até 40 cm e começa a girar (arranque)
#   GIRAR      q60–84  ciclo (2 voltas em 24 q = 2,5 voltas/s) — repetido em q84–108 só para ver
#   ARREMESSAR q108–162 armar (pernas/quadril/tronco), soltar a pedra (q115), acompanhar; pedra voa, passa por cima do fio e
#              enrola; as duas mãos vão para a linha; a meada cai no chão
#   PUXAR      q162–192 ciclo mão sobre mão (2 puxadas em 30 q) — repetido em q192–222 só para ver
# Biomecânica: design/research/biomecanica_reu.md. Conferências: conferir_reu.py.
import bpy, json, math, time, os
B_ = "D:/Pipa Verse/Pipa-Verse/tools/reu/"
for _f in ("lib_reu.py", "maos_reu.py", "objetos_reu.py"): exec(open(B_ + _f, encoding="utf-8").read())
modo("rapido")
T0 = time.time()
NOME = globals().get("NOME_ACAO", "reu_completo")
Q_FIM = 222
# ------------------------------------------------------------------ calibração das pegas (malha)
CAL_ARQ = B_ + "maos_calib.json"
def _cal():
    out = {}
    for l in ("Left", "Right"):
        for nome, esc in (("c62", 0.62), ("c85", 0.85)):
            D = {k: tuple(v * esc for v in PUNHO_LINHA[k]) for k in PUNHO_LINHA}; D["Thumb"] = POLEGAR[l]
            out[f"{nome}_{l}"] = achar_canal(l, D)
    out["pinca_Right"] = achar_pinca("Right")
    return out
if os.path.exists(CAL_ARQ) and not globals().get("RECALIBRAR"): CAL = json.load(open(CAL_ARQ))
else:
    CAL = _cal(); json.dump(CAL, open(CAL_ARQ, "w"), indent=1, default=list)
def _Dp(d): return {k: (tuple(tuple(x) for x in v) if k == "Thumb" else tuple(v)) for k, v in d.items()}
DC62 = {l: _Dp(CAL[f"c62_{l}"]["D"]) for l in ("Left", "Right")}
DC85 = {l: _Dp(CAL[f"c85_{l}"]["D"]) for l in ("Left", "Right")}
DPIN = _Dp(CAL["pinca_Right"]["D"])
CAN = {(k, l): (Vector(CAL[f"{k}_{l}"]["c"]), Vector(CAL[f"{k}_{l}"]["a"])) for k in ("c62", "c85") for l in ("Left", "Right")}
PIN_L = Vector(CAL["pinca_Right"]["p"])
DPIN_ABERTA = dict(DPIN); DPIN_ABERTA["Thumb"] = tuple((e[0] * 0.35, e[1], e[2] * 0.6) for e in DPIN["Thumb"])

# ------------------------------------------------------------------ referencial do corpo
B0 = O - F * 0.03
def Wp(f, l, u): return B0 + F * f + L * l + U * u
SH0 = {l: P(l + "Arm") for l in ("Left", "Right")}
base_pes(df_l=0.045, df_r=-0.05, lat=0.095)

# ------------------------------------------------------------------ bolso esquerdo (na malha do short, no referencial do quadril)
def _bolso():
    zerar(); corpo({"hip": Vector((0, 0, -0.012))})
    mods_medida(False); mav = malha_av(); mods_medida(True)
    nome = [o.name for o in AV if o.name.endswith("_7")][0]
    vs, ps = mav[nome]; bvh = BVHTree.FromPolygons(vs, ps)
    org = Wp(0.40, 0.088, 0.748); h = bvh.ray_cast(org, -F, 1.0)
    p, n = h[0], h[1]
    if n.dot(F) < 0: n = -n
    Mh = Wm("Hips")
    return Mh.inverted() @ p, (Mh.to_3x3().inverted() @ n).normalized()
BOLSO_L, BOLSO_N = _bolso()
def bolso_mundo():
    Mh = Wm("Hips"); return Mh @ BOLSO_L, (Mh.to_3x3() @ BOLSO_N).normalized()

# ------------------------------------------------------------------ giro, arremesso, fio
R_S = 0.40; R_H = 0.030; W0 = 2 * math.pi / 12          # raio da pedra, círculo da mão, velocidade (rad/quadro)
Q_RAMPA0, Q_GIRA, Q_ARR, Q_REL = 50, 60, 108, 115
TH_REL = math.radians(78.0)                             # pedra solta a 78° do ponto mais baixo (saída a 78° acima da horizontal)
PHI_GIRA = 0.5 * (W0 / (Q_GIRA - Q_RAMPA0)) * (Q_GIRA - Q_RAMPA0) ** 2
PHI_ARR = PHI_GIRA + W0 * (Q_ARR - Q_GIRA)
_WREL = Q_REL - Q_ARR
_D = (TH_REL - PHI_ARR) % (2 * math.pi)
while _D < _WREL * W0 * 1.15: _D += 2 * math.pi
K_REL = 2 * _D / (_WREL * W0) - 1.0                     # ω na soltura = K_REL·ω0
def phi(f):
    if f <= Q_RAMPA0: return 0.0
    if f <= Q_GIRA: return 0.5 * (W0 / (Q_GIRA - Q_RAMPA0)) * (f - Q_RAMPA0) ** 2
    if f <= Q_ARR: return PHI_GIRA + W0 * (f - Q_GIRA)
    t = min(f, Q_REL) - Q_ARR
    return PHI_ARR + W0 * t + (K_REL - 1) * W0 * t * t / (2 * _WREL)
Y_SPIN = (-L * 0.80 + F * 0.55 + U * 0.05).normalized()     # dedos para fora e para a frente
PALMA_SPIN = (-U * 0.75 + F * 0.10 - L * 0.30).normalized()
HC_KEYS = [(Q_ARR, Vector((0, 0, 0))), (Q_ARR + 3, Vector((-0.04, 0.0, -0.02))), (Q_REL, Vector((0.08, 0.03, 0.10))),
           (Q_REL + 5, Vector((0.16, 0.07, 0.24))), (Q_REL + 8, Vector((0.17, 0.08, 0.26)))]
HC0 = Wp(0.17, -0.47, 1.10)
def hc(f):
    v = canal(HC_KEYS, max(f, Q_ARR)) if f >= Q_ARR else Vector((0, 0, 0))
    return HC0 + F * v.x + L * v.y + U * v.z
def disco_c(f): return hc(f) - L * 0.035
def pedra_giro(f, ph=None):
    ph = phi(f) if ph is None else ph
    return disco_c(f) + R_S * (-U * math.cos(ph) + F * math.sin(ph))
def pinca_giro(f):
    ph = phi(f); r = R_H * (ss((f - Q_RAMPA0) / 8.0) if f < Q_GIRA else 1.0)
    if f > Q_REL: r *= max(0.0, 1 - (f - Q_REL) / 4.0)
    ps = ph + math.pi / 2
    return hc(f) + r * (-U * math.cos(ps) + F * math.sin(ps))
# soltura e voo
P_REL = pedra_giro(Q_REL)
V_REL = (U * math.sin(TH_REL) + F * math.cos(TH_REL)) * (K_REL * W0 * R_S)        # m/quadro
GQ = Vector((0, 0, -9.81 / 900.0))
TAU_AP = V_REL.z / -GQ.z
Q_APEX = Q_REL + TAU_AP
APEX = P_REL + V_REL * TAU_AP + GQ * 0.5 * TAU_AP ** 2
FIO_C = APEX - F * 0.08 - U * 0.30                       # fio passa 30 cm abaixo e 8 cm antes do topo do voo
R_FIO = 0.006
FIO_A = FIO_C + L * 6.0; FIO_B = FIO_C - L * 6.0
W_T = FIO_C + U * (R_FIO + R_LINHA)                      # onde a linha apoia no fio
Q_ENROLA = Q_APEX + 14
PSI0 = math.atan2((APEX - FIO_C).dot(F), (APEX - FIO_C).dot(U)); RHO0 = (APEX - FIO_C).length
PSI1 = math.pi + 2 * math.pi; RHO1 = 0.07
def pedra_voo(f):
    if f <= Q_APEX:
        t = f - Q_REL; return P_REL + V_REL * t + GQ * 0.5 * t * t
    u = ss((f - Q_APEX) / (Q_ENROLA - Q_APEX)) if f < Q_ENROLA else 1.0
    u2 = 1 - (1 - min(1.0, (f - Q_APEX) / (Q_ENROLA - Q_APEX))) ** 2
    psi = PSI0 + (PSI1 - PSI0) * u2; rho = RHO0 + (RHO1 - RHO0) * u2
    return FIO_C + rho * (F * math.sin(psi) + U * math.cos(psi))
def voltas_no_fio(f):
    if f <= Q_APEX: return 0.0, PSI0
    u2 = 1 - (1 - min(1.0, (f - Q_APEX) / (Q_ENROLA - Q_APEX))) ** 2
    psi = PSI0 + (PSI1 - PSI0) * u2
    return max(0.0, (psi - PSI0 - math.pi / 2) / (2 * math.pi)), psi
PIPA_POS = FIO_C + L * 0.40 - U * 0.33

# ------------------------------------------------------------------ puxar: linha W_T -> mãos
PB_ = Wp(0.20, 0.0, 0.95)
DIR_L = (W_T - PB_).normalized()
PT_ = PB_ + DIR_L * 0.30
Q_PUX, CIC_P = 162, 30
def lado_desvio(l): return (L if l == "Left" else -L)

# ------------------------------------------------------------------ corpo (canais)
def V3(f_, l_, u_): return Vector((f_, l_, u_))
K_HIP = [(0, V3(0, 0, -0.012)), (12, V3(-0.008, 0.014, -0.022)), (22, V3(0, 0.006, -0.016)), (32, V3(0.004, -0.008, -0.018)),
         (44, V3(0, 0.012, -0.015)), (Q_ARR, V3(0, 0.012, -0.015)), (Q_ARR + 3, V3(-0.028, -0.014, -0.034)),
         (Q_REL, V3(0.028, 0.012, -0.008)), (Q_REL + 5, V3(0.024, 0.010, -0.010)), (138, V3(0.0, 0.0, -0.018)), (Q_PUX, V3(-0.018, 0.0, -0.022))]
K_SP = [(0, 0), (12, 8), (22, 6), (32, 9), (44, -2), (Q_GIRA, -3), (Q_ARR, -3), (Q_ARR + 3, 4), (Q_REL, -9), (Q_REL + 5, -8), (138, -4), (Q_PUX, -6)]
K_SLAT = [(0, 0), (12, 7), (22, 2), (32, -3), (44, 4), (Q_ARR, 4), (Q_ARR + 3, 2), (Q_REL, 3), (Q_REL + 5, 2), (Q_PUX, 0)]
K_SYAW = [(0, 0), (12, 8), (22, 2), (32, -8), (44, -5), (Q_GIRA, -6), (Q_ARR, -6), (Q_ARR + 3, -16), (Q_REL, 8), (Q_REL + 5, 6), (138, 0), (Q_PUX, 0)]
K_HYAW = [(0, 0), (12, 4), (22, 1), (32, -4), (44, -3), (Q_ARR, -3), (Q_ARR + 3, -8), (Q_REL, 4), (Q_REL + 5, 3), (Q_PUX, 0)]
K_HPIT = [(0, 0), (12, 4), (22, 1), (32, 2), (44, 0), (Q_PUX, 0)]
K_CLR = [(0, (0, 0)), (20, (0, 0)), (32, (3, 6)), (44, (10, 4)), (Q_ARR, (10, 4)), (Q_ARR + 3, (12, -2)), (Q_REL, (16, 10)),
         (Q_REL + 5, (18, 6)), (140, (4, 4)), (Q_PUX, (6, 12))]
K_CLL = [(0, (0, 0)), (12, (0, 3)), (28, (2, 4)), (Q_ARR, (2, 4)), (Q_REL, (0, -2)), (140, (4, 4)), (Q_PUX, (6, 12))]
def onda_pux(f):
    t = (f - Q_PUX) % CIC_P
    pulso = 0.5 - 0.5 * math.cos(4 * math.pi * (t - 12) / CIC_P + math.pi)
    yaw = -5 * math.sin(2 * math.pi * (t + 1.5) / CIC_P)
    return pulso, yaw
def canais_corpo(f):
    X = {}
    hip = canal(K_HIP, f); sp = canal(K_SP, f); sl = canal(K_SLAT, f); sy = canal(K_SYAW, f); hy = canal(K_HYAW, f); hp = canal(K_HPIT, f)
    cr = canal(K_CLR, f); cll = canal(K_CLL, f)
    if Q_GIRA - 6 <= f <= Q_ARR + 3:                    # oscilação com a pedra (1 por volta; some no começo/fim)
        w = ss((f - (Q_GIRA - 6)) / 6.0) * (1 - ss((f - Q_ARR) / 3.0))
        ph = phi(f); sy += 2.0 * math.sin(ph) * w; sl += 1.0 * math.sin(ph + 1.0) * w; hip = hip + V3(0, 0.004 * math.sin(ph), 0) * w
    if f >= 140:                                   # a onda das puxadas entra aos poucos antes do laço (sem salto no q162)
        k = 1.0 if f >= Q_PUX else ss((f - 140) / (Q_PUX - 140))
        pu, yw = onda_pux(f); hip = hip + V3(-0.012 * pu, 0, -0.006 * pu) * k; sp += -3.0 * pu * k; sy += yw * k; hy += yw * 0.4 * k
    X["hip"] = F * hip.x + L * hip.y + U * hip.z
    X.update(sp=sp, slat=sl, syaw=sy, hyaw=hy, hpitch=hp, clav={"Right": cr, "Left": cll})
    return X

# ------------------------------------------------------------------ olhar
ELEV_MAX = 34.0          # a cabeça sobe no máximo ~34° para olhar o alto (o resto é dos olhos), pescoço sem jogar para trás
def alvo_olhar(f):
    a = _alvo_olhar(f); e = Wp(0.06, 0, 1.33); d = a - e; h = Vector((d.x, d.y, 0)); el = math.degrees(math.atan2(d.z, h.length))
    if el > ELEV_MAX: d = h.normalized() * math.cos(math.radians(ELEV_MAX)) + U * math.sin(math.radians(ELEV_MAX))
    return e + d.normalized() * 3.0
def _alvo_olhar(f):
    olhos_ = Wp(0.06, 0, 1.33)
    ks = [(0, Wp(3.0, 0, 1.25)), (8, Wp(0.75, 0.22, 0.72)), (16, Wp(0.70, 0.20, 0.74)), (24, Wp(0.6, 0.0, 0.70)),
          (34, Wp(0.7, -0.20, 0.75)), (44, Wp(0.9, -0.5, 1.0)), (56, PIPA_POS), (Q_REL, PIPA_POS)]
    if f <= Q_REL: return canal(ks, f)
    Q_VOLTA = Q_APEX + 2                       # olha a pedra subir e volta para a pipa antes do Puxar (q162 = laço)
    if f <= Q_VOLTA:
        w = ss((f - Q_REL) / 4.0); return PIPA_POS.lerp(pedra_voo(f), w * 0.7)
    return PIPA_POS.lerp(pedra_voo(Q_VOLTA), 0.7).lerp(PIPA_POS, ss((f - Q_VOLTA) / 8.0))

# ------------------------------------------------------------------ mãos
def polo_padrao(l, tipo):
    s = SH0[l]; fo = lado_desvio(l)
    if tipo == "baixo": return s - F * 0.30 + fo * 0.05 - U * 0.10
    if tipo == "giro": return s + fo * 0.22 - U * 0.32 - F * 0.06
    if tipo == "puxar": return s + fo * 0.45 - U * 0.15 + F * 0.05
    if tipo == "frente": return s - U * 0.35 + fo * 0.25 - F * 0.10
def _estado_atual(l):
    return P(l + "Hand"), Wm(l + "Hand").to_3x3().normalized()
def est_livre(l, wrist, y, palma, polo, D):
    return (wrist, quadro_mao(l, y, palma), polo, D)
def est_ponto(l, p_local, alvo, R3, polo, D):
    return (alvo - R3 @ p_local, R3, polo, D)
def est_canal(l, kind, C, e_t, polo, D, flex=0.0):
    """resolve a mão para o canal 'kind' (c62/c85) com centro em C e saída para e_t; devolve (punho, R3)"""
    global CANAL
    CANAL = {**CANAL, l: CAN[(kind, l)]}
    mao_canal(l, C, e_t, polo, flex=flex)
    w, R3 = _estado_atual(l)
    return (w, R3, polo, D)
def mistura(a, b, w):
    if w <= 0: return a
    if w >= 1: return b
    qa = a[1].to_quaternion(); qb = b[1].to_quaternion()
    if qa.dot(qb) < 0: qb = -qb
    return (a[0].lerp(b[0], w), qa.slerp(qb, w).to_matrix(), a[2].lerp(b[2], w), mistura_dedos(a[3], b[3], w))

# --- mão com PULSO RETO: o osso da mão segue o antebraço (sem dobra), o giro (prono/supinação) vai para os ossos Twist;
#     a palma aponta o mais perto possível de 'palma' (giro limitado a ±roll_max), + flexão/desvio pedidos (graus)
def est_reto(l, p_local, alvo, polo, palma=None, roll=0.0, flex=0.0, desvio=0.0, D=None, roll_max=110.0):
    zerar_braco(l)
    R3 = Wm(l + "Hand").to_3x3().normalized()
    for _ in range(4):
        wrist = alvo - R3 @ p_local
        for k in (1, 2, 3):
            b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
            if b: b.matrix_basis.identity()
        ik2(l + "Arm", l + "ForeArm", l + "Hand", wrist, polo)
        Rf = Wm(l + "ForeArm").to_3x3().normalized(); Rn = Rf @ R0_FH[l]
        ax = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        ang = 0.0
        if palma is not None:
            p0 = Rn @ PALMA[l]; p0 = (p0 - ax * p0.dot(ax)); pd = palma - ax * palma.dot(ax)
            if p0.length > 1e-6 and pd.length > 1e-6:
                p0.normalize(); pd.normalize(); ang = math.degrees(math.atan2(p0.cross(pd).dot(ax), p0.dot(pd)))
        ang = max(-roll_max, min(roll_max, ang + roll))
        Rn = Quaternion(ax, math.radians(ang)).to_matrix() @ Rn
        yv = (Rn @ Vector((0, 1, 0))).normalized(); pv = (Rn @ PALMA[l]).normalized(); lat = yv.cross(pv).normalized()
        if flex: Rn = Quaternion(lat, math.radians(flex)).to_matrix() @ Rn
        if desvio: Rn = Quaternion(pv, math.radians(desvio)).to_matrix() @ Rn
        R3 = Rn
    return (alvo - R3 @ p_local, R3, polo, D or ABERTA)

ZERO = Vector((0, 0, 0))
PALMA_L = {}     # ponto da palma (meio da palma, na pele) no espaço da mão — usado para encostar a mão no short
for _l in ("Left", "Right"):
    zerar(); _M = Wm(_l + "Hand"); _pn = (_M.to_3x3().normalized() @ PALMA[_l]).normalized()
    PALMA_L[_l] = _M.inverted() @ (P(_l + "Hand").lerp(P(_l + "HandMiddle1"), 0.55) + _pn * 0.010)
def est_repouso(l):
    fo = lado_desvio(l)
    return est_reto(l, ZERO, Wp(0.0, 0.180 * (1 if l == "Left" else -1), 0.705), polo_padrao(l, "baixo"), palma=-fo + F * 0.15, D=ABERTA)

# --- mão ESQUERDA: bolso -> meada -> linha
LE_KEYS = [(28, Wp(0.21, 0.075, 0.90)), (Q_ARR, Wp(0.21, 0.075, 0.90)), (Q_ARR + 3, Wp(0.18, 0.11, 0.87)),
           (Q_REL, Wp(0.16, 0.13, 0.86)), (Q_REL + 8, Wp(0.18, 0.10, 0.88))]
def e_esq(f):
    if f < 128: return (-L * 0.9 + U * 0.1).normalized()
    w = ss((f - 128) / 22.0); return ((-L * 0.9 + U * 0.1).normalized().lerp(DIR_L, w)).normalized()
def est_bolso(l, f):
    """palma encostada na boca do bolso (1 cm fora do short), dedos para baixo"""
    pb, nb = bolso_mundo()
    alvo = pb + nb * 0.016 + U * 0.012
    D = mistura_dedos(ABERTA, DC62[l], ss((f - 12) / 5.0)) if f > 12 else ABERTA
    return est_reto(l, PALMA_L[l], alvo, SH0[l] - F * 0.25 + lado_desvio(l) * 0.28 - U * 0.10, palma=-nb, flex=-10.0, D=D)
def est_esq(f):
    l = "Left"
    if f >= Q_PUX: return est_puxar(l, f)
    if f <= 12: return mistura(est_repouso(l), est_bolso(l, f), ss(f / 12.0))
    if f <= 17: return est_bolso(l, f)
    pb, nb = bolso_mundo()
    if f < 150:
        ks = [(17, est_bolso(l, 17)[0] + est_bolso(l, 17)[1] @ CAN[("c62", l)][0])] + LE_KEYS + [(150, PB_ + L * LADO_B + F * 0.03)]
        C = canal(ks, f)
        b = est_canal(l, "c62", C, e_esq(f), polo_padrao(l, "frente").lerp(polo_padrao(l, "puxar"), ss((f - 118) / 20.0)), DC62[l])
        if f < 23: return mistura(est_bolso(l, 17), b, ss((f - 17) / 6.0))
        return b
    # solta a meada (q153) e abre a mão embaixo: no começo do Puxar a esquerda está aberta em B e vai subir
    D = mistura_dedos(DC62[l], ABERTA, ss((f - 152) / 8.0))
    return est_canal(l, "c62", PB_ + L * LADO_B + F * 0.03, DIR_L, polo_padrao(l, "puxar"), D)

# --- mão DIREITA
PALMA_PEGA = (L * 0.85 + U * 0.15 + F * 0.1).normalized()   # palma para a esquerda (para a linha que pende da meada)
PALMA_GIRO = (-U * 0.85 + F * 0.25).normalized()            # palma para baixo, dedos para fora
def est_dir(f):
    l = "Right"
    if f >= Q_PUX: return est_puxar(l, f)
    rep = est_repouso(l)
    if f <= 20: return rep
    p32 = PEDRA_PEND[32] + U * 0.05
    if f <= 32:
        D = mistura_dedos(ABERTA, DPIN_ABERTA, ss((f - 20) / 8.0))
        if f > 29: D = mistura_dedos(DPIN_ABERTA, DPIN, ss((f - 29) / 3.0))
        p20 = rep[0] + rep[1] @ PIN_L
        alvo = canal([(20, p20), (26, p20.lerp(p32, 0.6) + F * 0.06 + U * 0.04), (32, p32)], f)
        st = est_reto(l, PIN_L, alvo, polo_padrao(l, "frente"), palma=PALMA_PEGA, D=D)
        return mistura(rep, st, ss((f - 20) / 6.0))
    if f <= 44:
        u = ss((f - 32) / 12.0)
        alvo = canal([(32, p32), (38, p32.lerp(hc(44), 0.5) + U * 0.08 + F * 0.05), (44, hc(44))], f)
        pal = PALMA_PEGA.lerp(PALMA_GIRO, u).normalized()
        return est_reto(l, PIN_L, alvo, polo_padrao(l, "frente").lerp(polo_padrao(l, "giro"), u), palma=pal, D=DPIN)
    if f <= Q_REL + 8:
        # giro: a pinça faz um círculo pequeno adiantado 90° da pedra; o punho circunda (flexão/desvio ±8°)
        ph = phi(f); alvo = pinca_giro(f)
        tilt = 8.0 * (min(1.0, (f - Q_RAMPA0) / 8.0) if f > Q_RAMPA0 else 0.0)
        D = DPIN if f <= Q_REL else mistura_dedos(DPIN, ABERTA, ss((f - Q_REL) / 3.0))
        pol = polo_padrao(l, "giro")
        if f > Q_ARR: pol = pol.lerp(SH0[l] - U * 0.35 - L * 0.15 - F * 0.15, ss((f - Q_ARR) / 10.0))
        flex = tilt * math.sin(ph); dv = tilt * 0.7 * math.cos(ph)
        if f > Q_REL: flex += -20 * ss((f - Q_REL) / 8.0)     # acompanhamento: mão solta para trás (abre)
        return est_reto(l, PIN_L, alvo, pol, palma=PALMA_GIRO, flex=flex, desvio=dv, D=D)
    # depois do arremesso: mão aberta desce e vai agarrar a linha em PT_ (canal c85)
    p_fim = est_dir_cache(Q_REL + 8)
    pfim = p_fim[0] + p_fim[1] @ PIN_L
    if f <= 146:
        alvo = canal([(Q_REL + 8, pfim), (134, Wp(0.16, -0.20, 1.04)), (146, PT_ + lado_desvio(l) * 0.05 + F * 0.03 - DIR_L * 0.03)], f)
        pal = PALMA_GIRO.lerp((L * 0.6 - F * 0.4 + U * 0.1).normalized(), ss((f - (Q_REL + 8)) / 20.0)).normalized()
        pol = (SH0[l] - U * 0.35 - L * 0.15 - F * 0.15).lerp(polo_padrao(l, "puxar"), ss((f - (Q_REL + 8)) / 20.0))
        return est_reto(l, PIN_L, alvo, pol, palma=pal, flex=-20 * (1 - ss((f - (Q_REL + 8)) / 10.0)), D=ABERTA)
    a = est_dir_cache(146)
    D = mistura_dedos(ABERTA, DC85[l], ss((f - 152) / 6.0))
    alvo = canal([(146, PT_ + lado_desvio(l) * 0.05 + F * 0.03 - DIR_L * 0.03), (153, PT_), (Q_PUX, PT_)], f)
    b = est_canal(l, "c85", alvo, DIR_L, polo_padrao(l, "puxar"), D)
    return mistura(a, b, ss((f - 146) / 7.0)) if f < 153 else b
_CACHE_D = {}
def est_dir_cache(f):
    if f not in _CACHE_D: _CACHE_D[f] = est_dir(f)
    return _CACHE_D[f]

# --- puxar (ciclo de 30 q): mão de cima puxa de PT_ a PB_; a outra sobe por fora e agarra em cima
LADO_B = 0.07         # embaixo, cada mão puxa para o seu lado (o braço não cruza o peito)
def est_puxar(l, f):
    PB_l = PB_ + lado_desvio(l) * LADO_B + F * 0.03
    t = (f - Q_PUX) % CIC_P
    t0 = 0.0 if l == "Right" else 15.0                    # quando essa mão começa a puxar
    tl = (t - t0) % CIC_P
    fo = lado_desvio(l)
    if tl <= 12:      # puxando (fechada)
        s = ss(tl / 12.0); C = PT_.lerp(PB_l, s); D = DC85[l]
    elif tl <= 15:    # abre embaixo
        C = PB_l; D = mistura_dedos(DC85[l], ABERTA, ss((tl - 12) / 3.0))
    elif tl <= 27:    # sobe por fora da linha
        u = (tl - 15) / 12.0; s = ss(u)
        C = PB_l.lerp(PT_, s) + fo * 0.07 * math.sin(math.pi * s) + F * 0.04 * math.sin(math.pi * s); D = ABERTA
    else:             # fecha em cima
        C = PT_; D = mistura_dedos(ABERTA, DC85[l], ss((tl - 27) / 3.0))
    return est_canal(l, "c85", C, DIR_L, polo_padrao(l, "puxar"), D)
def mao_segura_linha(l, f):
    """a mão está fechada na linha neste quadro? (para passar a linha pelo canal)"""
    if l == "Right":
        if f < 152: return False
        if f < Q_PUX: return f >= 155
    else:
        if f < Q_PUX: return False
    t = (f - Q_PUX) % CIC_P; tl = (t - (0.0 if l == "Right" else 15.0)) % CIC_P
    return tl <= 13.5 or tl >= 28.5

# ------------------------------------------------------------------ pedra antes do giro (pendurada da meada / da pinça)
PEDRA_PEND = {}
# desvios das mãos (afastar do corpo quando a malha encosta dentro): medidos por corrigir_reu.py e suavizados no tempo
DESV_ARQ = B_ + "desvios_maos.json"
DESV = {}
if os.path.exists(DESV_ARQ) and not globals().get("SEM_DESVIO"):
    for k, v in json.load(open(DESV_ARQ)).items():
        l, q = k.split(":"); DESV[(l, int(q))] = Vector(v)
def canon(f):
    """quadro equivalente dentro dos ciclos (Girar 60–83, Puxar 162–191): os laços continuam idênticos"""
    if Q_GIRA + 24 <= f < Q_ARR: return f - 24
    if Q_PUX + CIC_P <= f: return Q_PUX + (f - Q_PUX) % CIC_P
    return f
def pose_corpo_e_maos(f):
    corpo(canais_corpo(f))
    se = est_esq(f)
    mao_em("Left", se[0] + DESV.get(("Left", canon(f)), Vector()), se[1], se[2]); dedos("Left", se[3])
    sd = est_dir(f)
    mao_em("Right", sd[0] + DESV.get(("Right", canon(f)), Vector()), sd[1], sd[2]); dedos("Right", sd[3])
    olhar(alvo_olhar(f), 1.0)
    return se, sd

# meada: voltas de linha penduradas da mão esquerda (o maço passa pelo canal c62)
R_LOOP = 0.034
def meada_matriz(f):
    Mh = Wm("Left Hand".replace(" ", "")); c = Mh @ CAN[("c62", "Left")][0]; a = (Mh.to_3x3().normalized() @ CAN[("c62", "Left")][1]).normalized()
    z = U - a * U.dot(a); z.normalize()
    y = z.cross(a).normalized()
    M = Matrix((a, y, z)).transposed().to_4x4(); M.translation = c
    return M
def canal_m(l, kind):
    Mh = Wm(l + "Hand"); c = Mh @ CAN[(kind, l)][0]; a = (Mh.to_3x3().normalized() @ CAN[(kind, l)][1]).normalized()
    return c, a
def pinca_m():
    return Wm("RightHand") @ PIN_L

# ------------------------------------------------------------------ pedra pendurada (pêndulo amortecido, sem tranco)
def comp_pend(f):
    if f <= 32: return 0.02 + 0.18 * ss((f - 17) / 8.0)
    if f < 44: return 0.05
    return 0.05 + (R_S - 0.05) * ss((f - 44) / 6.0)
class Pendulo:
    def __init__(s, p): s.p = p.copy(); s.v = Vector()
    def passo(s, anc, comp, sub=6):
        dt = 1.0 / sub
        for _ in range(sub):
            s.v = s.v * (1 - 0.04 * dt) + GQ * dt; s.p = s.p + s.v * dt
            d = s.p - anc
            if d.length > comp:
                n = d.normalized(); s.p = anc + n * comp
                vr = s.v.dot(n)
                if vr > 0: s.v = s.v - n * vr
        return s.p.copy()
def saida_meada():
    c, a = canal_m("Left", "c62"); return c - a * 0.036          # a linha sai da meada por fora do vão polegar–indicador

# ------------------------------------------------------------------ linha: caminho, pele das mãos, reamostragem
def segmento(a, b, n, cai=0.0):
    out = []
    for i in range(1, n + 1):
        u = i / n; out.append(a.lerp(b, u) - U * (4 * cai * u * (1 - u)))
    return out
def pelo_canal(l, kind, vindo_de):
    """pontos da linha dentro da mão fechada: entra pelo lado do mindinho (ou do polegar, o mais perto de 'vindo_de')"""
    c, a = canal_m(l, kind)
    e1, e2 = c + a * 0.030, c - a * 0.030
    if (e2 - vindo_de).length < (e1 - vindo_de).length: e1, e2 = e2, e1
    return [e1.lerp(e2, i / 12) for i in range(13)]
def helice_fio(n_voltas, psi_fim):
    pts = []; rr = R_FIO + R_LINHA
    th_fim = 2 * math.pi * n_voltas
    k = max(2, int(th_fim / 0.25))
    for i in range(k + 1):
        th = th_fim * i / k
        pts.append(FIO_C + rr * (U * math.cos(th) + F * math.sin(th)) - L * 0.0035 * th / (2 * math.pi))
    return pts
def reamostrar(pts, n, maos):
    # densidade maior perto das mãos (curvas suaves onde a linha dobra nos dedos)
    seg = [(pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)]
    pesos = []
    for i in range(len(pts) - 1):
        m = (pts[i] + pts[i + 1]) / 2; dmin = min([(m - h).length for h in maos] + [9.0])
        pesos.append(seg[i] * (1.0 + 30.0 * math.exp(-(dmin / 0.06) ** 2)))
    tot = sum(pesos) or 1.0; out = [pts[0].copy()]; acc = 0.0; alvo = tot / (n - 1); j = 0; prox = alvo
    for i in range(len(pts) - 1):
        a, b, w = pts[i], pts[i + 1], pesos[i]
        while acc + w >= prox - 1e-12 and len(out) < n - 1:
            u = (prox - acc) / w if w > 0 else 0; out.append(a.lerp(b, u)); prox += alvo
        acc += w
    while len(out) < n: out.append(pts[-1].copy())
    return out[:n]
def fora_da_pele(pts, bvhs, fixos, it=8):
    """empurra os pontos da linha para fora da pele das mãos (raio da linha + 0,2 mm) e suaviza (curva lisa)"""
    folga = R_LINHA + 0.0002
    for _ in range(it):
        for i, p in enumerate(pts):
            for bv in bvhs:
                if bv is None: continue
                loc, nrm, idx, dist = bv.find_nearest(p, 0.03)
                if loc is None: continue
                s = (p - loc).dot(nrm)
                if s < folga: pts[i] = loc + nrm * folga; p = pts[i]
        nv = [p.copy() for p in pts]
        for i in range(1, len(pts) - 1):
            if i in fixos: continue
            nv[i] = pts[i] * 0.5 + (pts[i - 1] + pts[i + 1]) * 0.25
        pts[:] = nv
    for _ in range(4):
        for i, p in enumerate(pts):
            for bv in bvhs:
                if bv is None: continue
                loc, nrm, idx, dist = bv.find_nearest(p, 0.03)
                if loc is not None and (p - loc).dot(nrm) < folga: pts[i] = loc + nrm * folga; p = pts[i]
                # dentro de verdade (raios): empurra pela saída mais curta
                n_in = 0; melhor = None
                for dv in (Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 1, 0)), Vector((0, -1, 0)), Vector((0, 0, 1)), Vector((0, 0, -1))):
                    h = bv.ray_cast(p, dv, 0.05)
                    if h[0] is not None and h[1].dot(dv) > 0:
                        n_in += 1
                        if melhor is None or (h[0] - p).length < melhor[0]: melhor = ((h[0] - p).length, h[0], h[1])
                if n_in >= 5 and melhor: pts[i] = melhor[1] + melhor[2] * folga; p = pts[i]
    return pts

exec(open(B_ + "gerar_reu_laco.py", encoding="utf-8").read())
