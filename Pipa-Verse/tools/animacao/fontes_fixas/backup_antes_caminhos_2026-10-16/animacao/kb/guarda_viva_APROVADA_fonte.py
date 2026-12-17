# Golpes do avatar (05/10/2026, tarefa 5: "não tem opção de bater em ninguém, nem de dar soco, nem chutar").
# Escolha do Eduardo: combo de briga de rua — 1º aperto soco direto (mão esquerda, a da frente), 2º cruzado (direita),
# outro botão chute frontal. Mesmo método das aprovadas: cada quadro calculado (splines no tempo + IK).
# GOLPE = "soco_direto" | "soco_cruzado" | "chute". Cada clipe começa e termina na guarda.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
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


# ================================================================ GUARDA VIVA (kickboxing) — 06/10/2026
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

def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    quique = 0.5 - 0.5 * math.cos(TAU * fr / 15)                    # 0..1, 4 quiques por laço (2 Hz)
    esq = bump(fr, 14, 28)                                            # esquiva de cabeça para fora (para a direita do lutador)
    finta = pulso(fr, 37, 42, 52)                                     # finta de ombro + jab curto
    nivel = bump(fr, 36, 46)                                          # finta de nível (abaixa)
    lat = 0.038 * per(fr) - 0.035 * esq                              # peso de um pé para o outro (+ esquiva)
    fre = 0.015 * per(fr, 0.0, 30) + 0.025 * finta                   # frente/trás (a finta avança o peso)
    hz = HZ_GUARDA - 0.045 - 0.018 * (1 - quique) - 0.045 * nivel - 0.02 * esq
    giro = 10.0 * per(fr, 0.6) - 9.0 * finta + 5.0 * esq              # tronco gira (ombro esquerdo à frente na finta)
    inc = 17.0 + 2.5 * (1 - quique) + 8.0 * nivel + 4.0 * finta
    lado = 4.0 * per(fr, 1.2) - 9.0 * esq                            # inclinação lateral (esquiva tira a cabeça da linha)
    Mh = Wm("Hips"); Mh.translation = O + F * fre + L * lat + U * (hz - O.z); setW("Hips", Mh)
    rotW("Hips", Quaternion(U, math.radians(GIRO_BASE + giro * 0.4)))
    rotW("Hips", Quaternion(EIXO, math.radians(-inc * 0.3)))
    for i, b in enumerate(("Spine", "Spine1", "Spine2")):
        atraso = per(fr - 2 * (i + 1), 0.6) * 11.0 - 9.0 * pulso(fr - (i + 1), 37, 42, 52) + 5.0 * esq   # ombro rola com atraso
        rotW(b, Quaternion(U, math.radians((atraso * 0.6 - 6) / 3)))
        rotW(b, Quaternion(EIXO, math.radians(-inc * 0.7 / 3)))
        rotW(b, Quaternion(F, math.radians(lado / 3)))
    rotW("Neck", Quaternion(U, math.radians(-(GIRO_BASE + giro) * 0.55))); rotW("Head", Quaternion(U, math.radians(-(GIRO_BASE + giro) * 0.4)))
    rotW("Neck", Quaternion(EIXO, math.radians(inc * 0.75 - 12)))   # tronco curvado, olhar no adversário       # queixo baixo, olhos no adversário
    rotW("Neck", Quaternion(F, math.radians(-lado * 0.5)))
    info = {}
    # ---- pernas: pés plantados nos metatarsos; o calcanhar sobe mais no alto do quique
    for l in ("Left", "Right"):
        fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.40   # joelhos para fora
        p = (6.0 if l == "Left" else 14.0) + 6.0 * quique + (8.0 if l == "Right" else 0.0) * finta
        b = bola(l); a = tornozelo_pitch(b, p)
        for _ in range(40):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if tz_de(l, p) <= 18.0 or p >= 40: break
            p += 1.0; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if p > 0:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 35))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_de(l, p)), round((P(l + "Foot") - a).length, 3))
    # ---- braços: guarda alta (mão de trás na bochecha, da frente ~18 cm à frente do rosto), bombeando com atraso
    for l in ("Left", "Right"):
        fora = fora_de(l); sh = P(l + "Arm")
        f2 = fr - 2
        pump = 0.012 * per(f2, 0.0 if l == "Left" else math.pi, 30)
        if l == "Left":
            alvo = sh + F * (0.27 + pump) + U * (0.06 + 0.5 * pump) + fora * 0.01   # punho à frente do queixo (GTA: guarda solta)
            alvo = alvo + F * 0.13 * pulso(f2, 37, 42, 51)               # finta de jab: mão sai rápido ~13 cm e volta
        else:
            alvo = sh + F * (0.21 + 0.4 * pump) + U * (0.05 + pump) + fora * 0.01   # punho de trás no queixo, cotovelo aberto
        polo = sh - U * 0.25 + fora * 0.34 + F * 0.05   # cotovelos abertos (briga de rua)
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        R_g = quadro_mao(l, ante, -fora)
        Mh2 = Wm(l + "Hand"); Rn = R_g.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 85), (2, 95), (3, 70)):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        for k, ang in ((1, 20), (2, 35), (3, 30)):
            pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        upd()
        info[l + "M"] = round((P(l + "Hand") - alvo).length, 3)
    return info

NOME = "kb_guarda"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for o in ("laje_escalar_ref", "escada_mao_ref", "laje_ref"):
    ob = bpy.data.objects.get(o)
    if ob: ob.hide_set(True)
LOG = []
for i in range(N):
    info = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    LOG.append(f"{i:2d} E {info['Left']} D {info['Right']} mãoE {info['LeftM']} mãoD {info['RightM']}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros"); print("\n".join(LOG[::6]))
