# CÓPIA da kb/base_luta.py APROVADA (15/10/2026) para as REAÇÕES A GOLPE. Mudanças (só ativas com canais novos; X vazio = guarda idêntica):
#  X['cab'] = (extensão, lateral, giro) graus extras do pescoço/cabeça no referencial do peito (+ext = cabeça para trás)
#  X['dedo_max'] = dobra máx. dos dedos com o calcanhar erguido (padrão 35 = aprovada; lei permite 40)
#  X['p_auto'] = True: no passo (pé no ar) o calcanhar continua o valor calculado (sem saltar para dpp)
# Golpes do avatar (05/10/2026, tarefa 5: "não tem opção de bater em ninguém, nem de dar soco, nem chutar").
# Escolha do Eduardo: combo de briga de rua — 1º aperto soco direto (mão esquerda, a da frente), 2º cruzado (direita),
# outro botão chute frontal. Mesmo método das aprovadas: cada quadro calculado (splines no tempo + IK).
# GOLPE = "soco_direto" | "soco_cruzado" | "chute". Cada clipe começa e termina na guarda.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"   # 16/10: cópia idêntica no projeto (o scratchpad antigo foi apagado)
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
ss = g["ss"]; lerp = g["lerp"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
H_ANK = g["H_ANK"]; D_BOLA = g["D_BOLA"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
LAT = {l: (A0[l] - O).dot(L) for l in ("Left", "Right")}
MH0 = Wm("Hips").copy()
def V(f, lat, z): return O + F * f + L * lat + U * (z - O.z)
def fora_de(l): return L if l == "Left" else -L

def spline(knots, t):
    if t <= knots[0][0]: return knots[0][1] * 1.0
    if t >= knots[-1][0]: return knots[-1][1] * 1.0
    i = max(k for k in range(len(knots) - 1) if knots[k][0] <= t)
    (t0, v0), (t1, v1) = knots[i], knots[i + 1]
    def tang(k):
        if k == 0 or k == len(knots) - 1: return v0 * 0.0
        (ta, va), (tb, vb) = knots[k - 1], knots[k + 1]
        return (vb - va) / (tb - ta)
    m0, m1 = tang(i), tang(i + 1); h = t1 - t0; x = (t - t0) / h
    return v0 * (2 * x ** 3 - 3 * x ** 2 + 1) + m0 * ((x ** 3 - 2 * x ** 2 + x) * h) + v1 * (-2 * x ** 3 + 3 * x ** 2) + m1 * ((x ** 3 - x ** 2) * h)

def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0

# ---------------------------------------------------------------- guarda (base de todos os golpes)
PE_GUARDA = {"Left": (0.12, 0.10), "Right": (-0.13, -0.11)}            # (frente, lado) dos tornozelos
HZ_GUARDA = 0.705
def bola(l, f=None, lat=None):
    f0, l0 = PE_GUARDA[l]
    return V((f if f is not None else f0) + D_BOLA, lat if lat is not None else l0, O.z + 0.014)
def guarda_mao(l, sh):
    """punho fechado na frente do queixo, cotovelo para baixo"""
    fora = fora_de(l)
    return sh + F * 0.20 + U * 0.02 - fora * 0.07


# ================================================================ BASE DOS GOLPES = GUARDA VIVA APROVADA (06/10/2026) + canais X
# Pedido do Eduardo: "o corpo precisa se mexer mais, falta gingado, falta finta". Base ortodoxa (pé e mão esquerdos à
# frente), corpo de lado ~28°, peso nos metatarsos (calcanhares erguidos), joelhos flexionados.
# Laço de 60 q (2 s, sem emenda): quique de 2 Hz (kickboxing holandês, 1,8 cm), peso balançando de um pé para o outro
# e para a frente/trás, tronco e ombros girando com atraso (ombro rola), mãos bombeando na guarda com 2 q de atraso,
# uma ESQUIVA de cabeça para fora (q 14-28) e uma FINTA de ombro/jab com queda de nível (q 38-50).
N = 60
TAU = 2 * math.pi
def per(k, fase=0.0, n=N): return math.sin(TAU * (k / n) + fase)
def bump(fr, a, b):
    """0 fora de [a,b]; sobe e desce suave (seno²) dentro"""
    if fr <= a or fr >= b: return 0.0
    return math.sin(math.pi * (fr - a) / (b - a)) ** 2
def pulso(fr, a, pico, b):
    """sobe rápido até o pico e volta mais devagar (finta: sai rápido, volta)"""
    if fr <= a or fr >= b: return 0.0
    if fr <= pico: x = (fr - a) / (pico - a); return math.sin(x * math.pi / 2) ** 2
    x = (fr - pico) / (b - pico); return math.cos(x * math.pi / 2) ** 2
GIRO_BASE = 20.0   # 06/10: referência do Eduardo = luta do GTA V (briga de rua): mais de frente, curvado, cotovelos abertos
# base de lutador (pesquisa: pés a ~1,1x a largura dos ombros, pé da frente à frente, de trás atrás; joelhos para fora)
PE_GUARDA = {"Left": (0.19, 0.12), "Right": (-0.19, -0.13)}
# só o lutador aparece (a cena tinha pipa/mochila de outro teste)
for _o in bpy.context.scene.objects:
    if _o.type in ('MESH', 'CURVE', 'EMPTY') and _o.name not in ("Default", "unified-face") and _o.parent is not G and _o.name != "model":
        _o.hide_set(True)
    if _o.parent is G and _o.name not in ("Default", "unified-face"): _o.hide_set(True)

# ---- perna anatômica (07/10, Eduardo: "parece que o avatar é de borracha"): o ik2 só aponta os ossos e deixa a coxa
#  girar solta em torno de si (até 150° no chute) e o joelho dobrar de lado. Aqui o joelho dobra SÓ na dobradiça dele
#  e a rótula aponta para o polo (a coxa gira junto com a direção do joelho, como num quadril de verdade).
def _quadro(a, b):
    b = (b - a * b.dot(a)).normalized(); return Matrix((a, b, a.cross(b))).transposed()
def _dobradica(l):
    bu, bl, bf, bt = (G.data.bones[l + n] for n in ("UpLeg", "Leg", "Foot", "ToeBase"))
    fw = (bt.head_local - bf.head_local); fw.z = 0.0; fw.normalize()        # frente do repouso (espaço da armadura)
    cx = (bl.head_local - bu.head_local).normalized(); cn = (bf.head_local - bl.head_local).normalized()
    hu = bu.matrix_local.to_3x3().normalized().inverted() @ cx.cross(fw).normalized()
    hl = bl.matrix_local.to_3x3().normalized().inverted() @ cn.cross(fw).normalized()
    return hu, hl, (bl.head_local - bu.head_local).length, (bf.head_local - bl.head_local).length
DOBR = {l: _dobradica(l) for l in ("Left", "Right")}
def ik_perna(l, alvo, polo, s=1.0):
    hu, hl, la, lb = DOBR[l]; Y = Vector((0, 1, 0))
    H = P(l + "UpLeg"); d = alvo - H; dist = min(d.length, (la + lb) * 0.999); n = d.normalized()
    ca = max(-1, min(1, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    v = polo - H; v = (v - n * v.dot(n)).normalized()
    K = H + n * la * ca + v * la * sa; y1 = (K - H).normalized(); y2 = (H + n * dist - K).normalized()
    dob = y1.cross(v).normalized()
    for osso, eixo, hloc in ((l + "UpLeg", y1, hu), (l + "Leg", y2, hl)):
        M0 = Wm(osso); R1 = _quadro(eixo, dob) @ _quadro(Y, hloc).inverted()
        q = M0.to_3x3().normalized().to_quaternion().slerp(R1.to_quaternion(), s)
        M = q.to_matrix().to_4x4(); M.translation = M0.translation; setW(osso, M @ Matrix.Diagonal(M0.to_scale().to_4d()))

# ---- base dos golpes (06/10): a mesma guarda aprovada + canais extras X (todos aditivos; X vazio = guarda idêntica)
#  fase: quadro da guarda usado como base; hf/hl/hz: quadril (m); gq: giro do quadril; gs: giro dos ombros (graus,
#  negativo = ombro esquerdo à frente); inc/lado: inclinação; pe[l] = (frente, lado, altura, calcanhar°);
#  braco[l] = (peso 0..1, alvo no mundo, "baixo"|"dentro"|None p/ a palma, polo extra)
JOELHO_FORA = globals().get("JOELHO_FORA", 0.40)
CALC_TRAS = globals().get("CALC_TRAS", 14.0)
TZ3D = JOELHO_FORA < 0.40                            # joelho alinhado: a canela sai do plano -> medir o tornozelo em 3D
def _a0(l):
    ml = {b: G.data.bones[l + b] for b in ("Leg", "Foot", "ToeBase")}
    return math.degrees((ml["Foot"].head_local - ml["Leg"].head_local).angle(ml["ToeBase"].head_local - ml["Foot"].head_local))
A0_3D = {l: _a0(l) for l in ("Left", "Right")}
def _pe_local(l):
    bf = G.data.bones[l + "Foot"]
    return bf.matrix_local.to_3x3().normalized().inverted() @ (G.data.bones[l + "ToeBase"].head_local - bf.head_local).normalized()
PE_LOCAL = {l: _pe_local(l) for l in ("Left", "Right")}
def dorsi3d(l, p, Ry):                               # mesma conta do tornozelo.py, com o pé já na inclinação p que vai receber
    Rf = Ry.to_matrix() @ Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
    fw = Rf @ PE_LOCAL[l]; s_ = P(l + "Foot") - P(l + "Leg")
    return math.degrees(s_.angle(fw)) - A0_3D[l]        # calcanhar de trás na guarda (graus); joelho alinhado pede mais   # 0,40 = guarda aprovada 06/10 (joelhos abertos); 07/10 Eduardo: "base muito aberta"
for _pb in G.pose.bones: _pb.matrix_basis.identity()
upd(); R0_S2 = Wm("Spine2").to_3x3().normalized()
def pose(fr, X=None):
    X = X or {}
    fr_g = X.get("fase", fr)
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    _fr = fr; fr = fr_g
    quique = 0.5 - 0.5 * math.cos(TAU * fr / 15)                    # 0..1, 4 quiques por laço (2 Hz)
    esq = bump(fr, 14, 28)                                            # esquiva de cabeça para fora (para a direita do lutador)
    finta = pulso(fr, 37, 42, 52)                                     # finta de ombro + jab curto
    fj = X.get("jab_fase", fr)                                        # 07/10: jab da guarda avulso (Unity) usa a fase do jab
    if TZ3D: finta = pulso(fj, 38, 40.5, 49)                          # 07/10: jab de verdade, rápido (Eduardo: "soco xoxo")
    nivel = bump(fr, 36, 46)                                          # finta de nível (abaixa)
    lat = 0.038 * per(fr) - 0.035 * esq                              # peso de um pé para o outro (+ esquiva)
    fre = 0.015 * per(fr, 0.0, 30) + (0.10 if TZ3D else 0.025) * finta                   # frente/trás (a finta avança o peso)
    hz = HZ_GUARDA - 0.045 - 0.018 * (1 - quique) - 0.045 * nivel - 0.02 * esq
    giro = 10.0 * per(fr, 0.6) - (24.0 if TZ3D else 9.0) * finta + 5.0 * esq              # tronco gira (ombro esquerdo à frente na finta)
    inc = 17.0 + 2.5 * (1 - quique) + 8.0 * nivel + (12.0 if TZ3D else 4.0) * finta
    lado = 4.0 * per(fr, 1.2) - 9.0 * esq                            # inclinação lateral (esquiva tira a cabeça da linha)
    fre += X.get("hf", 0.0); lat += X.get("hl", 0.0); hz += X.get("hz", 0.0); inc += X.get("inc", 0.0); lado += X.get("lado", 0.0)
    Mh = Wm("Hips"); Mh.translation = O + F * fre + L * lat + U * (hz - O.z); setW("Hips", Mh)
    rotW("Hips", Quaternion(U, math.radians(GIRO_BASE + giro * 0.4 + X.get("gq", 0.0))))
    rotW("Hips", Quaternion(EIXO, math.radians(-inc * 0.3)))
    if X.get("pq", 0.0):                                               # chute: a bacia tomba para trás (o quadril do chute sobe)
        rotW("Hips", Quaternion((L - F * L.dot(F)).normalized(), math.radians(X["pq"])))
    for i, b in enumerate(("Spine", "Spine1", "Spine2")):
        atraso = per(fr - 2 * (i + 1), 0.6) * 11.0 - (24.0 * pulso(fj - (i + 1) * 0.5, 38, 40.5, 49) if TZ3D else 9.0 * pulso(fr - (i + 1), 37, 42, 52)) + 5.0 * esq   # ombro rola com atraso
        rotW(b, Quaternion(U, math.radians((atraso * 0.6 - 6 + X.get("gs", 0.0) - X.get("gq", 0.0)) / 3)))
        rotW(b, Quaternion(EIXO, math.radians(-inc * 0.7 / 3)))
        rotW(b, Quaternion(F, math.radians(lado / 3)))
    _gt = GIRO_BASE + giro + X.get("gs", 0.0)                         # a cabeça compensa o giro: olhos no alvo
    rotW("Neck", Quaternion(U, math.radians(-_gt * 0.55))); rotW("Head", Quaternion(U, math.radians(-_gt * 0.4)))
    rotW("Neck", Quaternion(EIXO, math.radians(inc * 0.75 - 12)))   # tronco curvado, olhar no adversário       # queixo baixo, olhos no adversário
    rotW("Neck", Quaternion(F, math.radians(-lado * 0.5)))
    if X.get("olhar"):                                                 # golpes: rosto aponta para o adversário, em pé
        alvo_o = O + F * 1.2 + U * (X.get("olhar_z", 1.0) - O.z)
        Rr = (G.matrix_world.to_3x3() @ G.data.bones["Head"].matrix_local.to_3x3()).normalized().inverted()
        for osso, frac in (("Neck", 0.5), ("Head", 1.0)):
            Mw = Wm("Head").to_3x3().normalized(); fwd = (Mw @ (Rr @ F)).normalized(); up = (Mw @ (Rr @ U)).normalized()
            d = (alvo_o - P("Head")).normalized()
            q = fwd.rotation_difference(d)
            up2 = q @ up; up_q = (U - d * U.dot(d)).normalized(); up2 = (up2 - d * up2.dot(d)).normalized()
            rol = math.atan2(up2.cross(up_q).dot(d), up2.dot(up_q))
            frac = frac * X.get("olhar_w", 1.0)
            rotW(osso, Quaternion(d, rol * frac) @ Quaternion(q.axis, q.angle * frac) if q.angle > 1e-6 else Quaternion(d, rol * frac))
    if X.get("cab"):
        _e, _la, _ro = X["cab"]
        _R = Wm("Spine2").to_3x3().normalized() @ R0_S2.inverted()
        _ex, _ef, _eu = (_R @ EIXO).normalized(), (_R @ F).normalized(), (_R @ U).normalized()
        for _o, _w in (("Neck", 0.5), ("Head", 0.5)):
            rotW(_o, Quaternion(_ex, math.radians(_e * _w))); rotW(_o, Quaternion(_ef, math.radians(_la * _w))); rotW(_o, Quaternion(_eu, math.radians(_ro * _w)))
    info = {}
    # ---- pernas: pés plantados nos metatarsos; o calcanhar sobe mais no alto do quique
    for l in ("Left", "Right"):
        _pe = tuple(X.get("pe", {}).get(l, (0.0, 0.0, 0.0, 0.0))) + (0.0,)
        dpf, dpl, dpz, dpp, dyaw = _pe[:5]
        Ry = Quaternion(U, math.radians(dyaw))                          # giro do pé no metatarso (ex.: direto, gancho)
        fora = fora_de(l); polo = P(l + "UpLeg") + Ry @ (F * 0.6 + fora * (JOELHO_FORA + X.get("jf", 0.0)))   # joelhos (giram com o pé)
        p = (6.0 if l == "Left" else CALC_TRAS) + 6.0 * quique + (8.0 if l == "Right" else 0.0) * finta + dpp
        f0, l0 = PE_GUARDA[l]; b = bola(l, f0 + dpf, l0 + dpl) + U * dpz
        def _tz(pp): return b + Ry @ (tornozelo_pitch(b, pp) - b)
        a = _tz(p)
        wc, alvo_c, polo_c, ponta_c, wpe = (tuple(X.get("chute", {}).get(l, (0.0, None, None, 0.0))) + (None,))[:5]   # perna do chute (06/10)
        if wpe is None: wpe = wc                                        # wpe: quanto o pé segue o chute (07/10: na descida já volta reto)
        for _ in range(200 if TZ3D else 40):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if (dorsi3d(l, p, Ry) if TZ3D else tz_de(l, p)) <= 18.0 or p >= X.get("calc_max", 75 if TZ3D else 40): break   # (golpes que agacham podem ir mais na ponta do pé)
            p += 0.2 if TZ3D else 1.0; a = _tz(p)                     # (passo fino no modo novo: degraus de 1° tremiam)
        if wc > 0.0:                                                    # chute: sai do pé plantado e segue a trajetória
            a = a.lerp(alvo_c, wc); polo = polo.lerp(polo_c, wc)
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            ik_perna(l, a, polo, ss(wc))                  # sai do ik2 da guarda para a perna anatômica
        if dpz > 0.002 and l in X.get("pe", {}) and not X.get("p_auto"): p = dpp
        Rf = Ry.to_matrix() @ Quaternion(EIXO, math.radians(-p - (ponta_c if wc > 0.0 else 0.0))).to_matrix() @ RF[l]   # (chute: já na direção do pouso, só em ponta)
        if wc > 0.0:
            # pé do chute: tornozelo neutro do repouso em relação à canela + ponta do pé (flexão plantar ponta_c ≤ 35°)
            ml = {b: G.data.bones[b].matrix_local for b in (l + "Leg", l + "Foot", l + "ToeBase")}
            Wl = Wm(l + "Leg").to_3x3().normalized(); Mw3 = G.matrix_world.to_3x3().normalized()
            Rrel = ml[l + "Leg"].to_3x3().normalized().inverted() @ ml[l + "Foot"].to_3x3().normalized()
            Rk = Wl @ Rrel
            dedo = (Wl @ ml[l + "Leg"].to_3x3().normalized().inverted() @ (ml[l + "ToeBase"].translation - ml[l + "Foot"].translation)).normalized()
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); eixo_p = dedo.cross(canela).normalized()
            Rk = Quaternion(eixo_p, math.radians(min(35.0, ponta_c))).to_matrix() @ Rk
            Rf = Rf.to_quaternion().slerp(Rk.to_quaternion(), min(wc, wpe)).to_matrix()
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if p > 0:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(Ry @ EIXO, math.radians(min(p, X.get("dedo_max", 35)) * (1.0 - wc))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_de(l, p)), round((P(l + "Foot") - a).length, 3))
    # ---- braços: guarda alta (mão de trás na bochecha, da frente ~18 cm à frente do rosto), bombeando com atraso
    for l in ("Left", "Right"):
        cl = X.get("clav", {}).get(l, 0.0)                            # 07/10: clavícula leva o ombro para frente (protração)
        if abs(cl) > 0.01 and (l + "Shoulder") in G.pose.bones:
            rotW(l + "Shoulder", Quaternion(U, math.radians(-cl if l == "Left" else cl)))
        fora = fora_de(l); sh = P(l + "Arm")
        f2 = fr - 2
        pump = 0.012 * per(f2, 0.0 if l == "Left" else math.pi, 30)
        if l == "Left":
            alvo = sh + F * (0.27 + pump) + U * (0.06 + 0.5 * pump) + fora * 0.01   # punho à frente do queixo (GTA: guarda solta)
            if TZ3D: alvo = alvo.lerp(sh + (F + U * 0.12 - L * 0.05).normalized() * 0.415, pulso(fj, 38, 40.5, 49))   # 07/10: braço todo esticado no rosto
            else: alvo = alvo + F * 0.13 * pulso(f2, 37, 42, 51)               # finta de jab: mão sai rápido ~13 cm e volta
        else:
            alvo = sh + F * (0.21 + 0.4 * pump) + U * (0.05 + pump) + fora * 0.01   # punho de trás no queixo, cotovelo aberto
            if TZ3D: alvo = alvo + (F * 0.07 + fora * 0.04) * pulso(fj, 37.5, 40.5, 49.5)   # acompanha o rosto que avança no jab
        polo = sh - U * 0.25 + fora * 0.34 + F * 0.05   # cotovelos abertos (briga de rua)
        if TZ3D and l == "Right":                                       # 07/10: no jab da guarda o cotovelo de trás desce (guarda)
            polo = polo.lerp(sh - U * 0.50 + fora * 0.18 + F * 0.05, pulso(fj, 37.5, 40.5, 49.5))
        wb, alvo_b, palma, polo_b = X.get("braco", {}).get(l, (0.0, None, None, None))
        if alvo_b is not None and wb > 0.0:
            alvo = alvo.lerp(alvo_b, wb)
            if polo_b is not None: polo = polo.lerp(polo_b, min(1.0, wb * 1.5))
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        R_g = quadro_mao(l, ante, -fora)
        jw = pulso(fj, 38, 40.5, 49) if (l == "Left" and TZ3D) else 0.0     # jab da guarda: punho gira (palma para baixo)
        if jw > 0.0 and palma is None:
            R_p = quadro_mao(l, ante, (-U - ante * (-U).dot(ante)).normalized())
            R_g = R_g.to_quaternion().slerp(R_p.to_quaternion(), min(1.0, jw * 1.3)).to_matrix()
        if palma is not None and wb > 0.0:
            pdir = palma.copy() if isinstance(palma, Vector) else {"baixo": -U, "dentro": -fora, "tras": (-F * 0.85 + U * 0.15).normalized()}.get(palma, U)   # tras: palma para o lutador (uppercut); Vector = direção dada (16/10, reações que giram)
            pdir = (pdir - ante * pdir.dot(ante)).normalized()
            R_p = quadro_mao(l, ante, pdir)
            R_g = R_g.to_quaternion().slerp(R_p.to_quaternion(), min(1.0, wb)).to_matrix()
        Mh2 = Wm(l + "Hand"); Rn = R_g.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        if X.get("punho_novo") or jw > 0.0 or TZ3D:                  # (07/10: base nova = sempre, inclusive na guarda)
            # 06/10 (Eduardo: "o pulso não pode ficar assim"): o giro da mão passa para o antebraço (pulso reto, sem a pele
            # torcer); o eixo é cotovelo->pulso, então o pulso não sai do lugar
            # 07/10 (Eduardo: "a malha ta distorcendo entre o braço e antebraço, isso não pode acontecer nunca"): girar o osso
            # do antebraço inteiro torcia o COTOVELO. Agora o antebraço não gira: o giro da mão (medido em relação ao repouso)
            # vai para os ossos de torção do antebraço, como rádio/ulna: 1/4 perto do cotovelo, 1/2 no meio, 3/4 perto do pulso
            r0 = G.data.bones[l + "ForeArm"].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[l + "Hand"].matrix_local.to_3x3().normalized()
            Rf = Wm(l + "ForeArm").to_3x3().normalized(); qd = (r0.inverted() @ Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
            tw = 2 * math.atan2(qd.y, qd.w)
            if tw > math.pi: tw -= 2 * math.pi
            if tw < -math.pi: tw += 2 * math.pi
            eixo_a = (P(l + "Hand") - P(l + "ForeArm")).normalized()
            for k, f in ((1, 0.25), (2, 0.5), (3, 0.75)):
                b_ = f"{l}ForeArmTwist{k}Bind"
                if b_ in G.pose.bones: G.pose.bones[b_].matrix_basis.identity(); upd(); rotW(b_, Quaternion(eixo_a, tw * f))
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 85), (2, 95), (3, 70)):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        if X.get("punho_novo") or jw > 0.0:                            # polegar fechado por cima do indicador (busca: 2,7 mm)
            # 07/10 (Eduardo: dedo entrando na mão no fim): só fecha enquanto o soco sai (peso do soco), na guarda = polegar da guarda
            wp = max(X.get("punho_w", {}).get(l, 0.0), min(1.0, jw * 1.5))
            pol = ((20, 0, -30 if l == "Left" else 30), (30, 0, 0), (24, 0, 0)); gua = ((20, 0, 0), (35, 0, 0), (30, 0, 0))
            for k, e, e0 in zip((1, 2, 3), pol, gua):
                pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'
                pb.rotation_euler = tuple(math.radians(v0 + (v - v0) * wp) for v, v0 in zip(e, e0))
        else:
            for k, ang in ((1, 20), (2, 35), (3, 30)):
                pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        upd()
        info[l + "M"] = round((P(l + "Hand") - alvo).length, 3)
    return info

