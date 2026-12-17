# Gari varrendo (29/10/2026) — arquivo próprio: Animacoes/Blender/gari_varrer_2026-10-29.blend.
# Vassoura conduzida pelo caminho das cerdas no chão; mãos por IK no cabo; tronco/quadril/cabeça acompanham; pés fixos.
import bpy, math
from mathutils import Vector, Matrix, Quaternion

ARM = bpy.data.objects["Genies"]
VAS = bpy.data.objects["vassoura"]
N = 72                      # 2,4 s a 30 q/s, 2 varridas (36 q cada)
O = Vector((4.0, 48.0996, 0.0))
PX0, PY0, PX1, PY1 = 0.46, 0.40, 0.14, 0.46   # cerdas: começo e fim da varrida (direita, frente)
TX, TY, TZ = -0.10, 0.30, 0.95               # para onde aponta o cabo
LEAN = 22
ZL, ZR = 0.99, 0.90                          # altura das mãos no cabo
ESC_VAS = 0.85              # vassoura de 1,28 m para o avatar de 1,35 m
R_CABO = 0.0125             # raio real de cabo de vassoura (~25 mm de diâmetro)

def L(xr, yf, z):           # direita, frente, cima (o avatar olha para −Y, esquerda em +X)
    return O + Vector((-xr, -yf, z))

def ss(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)

# ---------- vassoura: cabo mais fino (só os vértices do cabo) ----------
def afinar_cabo():
    me = VAS.data
    if me.get("cabo_afinado"): return
    for v in me.vertices:
        if v.co.z > 0.26:
            xy = Vector((v.co.x, v.co.y))
            if xy.length > 1e-6:
                k = (R_CABO / ESC_VAS) / 0.0228
                v.co.x *= k; v.co.y *= k
    me["cabo_afinado"] = 1
    me.update()
    VAS.scale = (ESC_VAS, ESC_VAS, ESC_VAS)

# ---------- caminho das cerdas (ponto de contato no chão) ----------
def cerdas(f):
    u = (f % 36) / 36.0
    A = Vector((PX0, PY0)); B = Vector((PX1, PY1))       # varre da direita para o meio
    if u < 0.62:                                             # arrasto no chão
        w = ss(u / 0.62); p = A.lerp(B, w); z = 0.0
    else:                                                    # levanta 4 cm e volta
        w = ss((u - 0.62) / 0.38); p = B.lerp(A, w); z = 0.04 * math.sin(math.pi * w)
    return p, z, u

def topo(f):                 # para onde aponta o cabo (perto do peito, à esquerda)
    p, z, u = cerdas(f)
    lado = (p.x - 0.22) * 0.25
    return L(TX + lado, TY, TZ)

def pose_vassoura(f):
    p, z, u = cerdas(f)
    B = L(p.x, p.y, z)
    d = (topo(f) - B).normalized()
    fwd = Vector((0, -1, 0)); x = (fwd - d * fwd.dot(d)).normalized()
    y = d.cross(x)
    M = (Matrix((x, y, d)).transposed() @ Matrix.Diagonal((ESC_VAS,)*3)).to_4x4(); M.translation = B
    return M, B, d

def no_cabo(B, d, z_alvo):   # ponto do cabo numa altura
    s = (z_alvo - B.z) / d.z
    return B + d * s, s

# ---------- montagem: ação nova, empties alvo, IK ----------
def empty(nome):
    e = bpy.data.objects.get(nome)
    if e is None:
        e = bpy.data.objects.new(nome, None); bpy.context.scene.collection.objects.link(e)
        e.empty_display_size = 0.03
    return e

def limpar_restricoes():
    for pb in ARM.pose.bones:
        for c in list(pb.constraints):
            if c.name.startswith("G_"): pb.constraints.remove(c)

def preparar():
    afinar_cabo()
    ARM.animation_data_create()
    act = bpy.data.actions.get("gari_varrer") or bpy.data.actions.new("gari_varrer")
    ARM.animation_data.action = None
    for pb in ARM.pose.bones:
        pb.rotation_mode = "QUATERNION"; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    VAS.animation_data_create(); VAS.animation_data.action = None
    VAS.rotation_mode = "QUATERNION"
    limpar_restricoes()
    alvos = {}
    for lado in ("Left", "Right"):
        for k in ("mao", "cot", "pe", "joe"):
            alvos[lado + k] = empty(f"G_{k}_{lado}")
    for lado in ("Left", "Right"):
        c = ARM.pose.bones[lado + "Hand"].constraints.new("IK"); c.name = "G_IK"; c.use_tail = False
        c.target = alvos[lado + "mao"]; c.pole_target = alvos[lado + "cot"]; c.chain_count = 3; c.pole_angle = math.radians(-90)
        c2 = ARM.pose.bones[lado + "Hand"].constraints.new("COPY_ROTATION"); c2.name = "G_ROT"; c2.target = alvos[lado + "mao"]
        c3 = ARM.pose.bones[lado + "Foot"].constraints.new("IK"); c3.name = "G_IK"; c3.use_tail = False
        c3.target = alvos[lado + "pe"]; c3.pole_target = alvos[lado + "joe"]; c3.chain_count = 3; c3.pole_angle = math.radians(-90)
    return act, alvos

# ---------- mão no cabo ----------
D = ARM.data
def rest3(n): return (ARM.matrix_world.to_3x3() @ D.bones[n].matrix_local.to_3x3())
def head(n): return ARM.matrix_world @ D.bones[n].head_local

def frame_mao_rest(lado):
    R0 = rest3(lado + "Hand")
    f0 = (head(lado + "HandMiddle1") - head(lado + "Hand")).normalized()
    t0 = head(lado + "HandThumb1") - head(lado + "Hand"); t0 = (t0 - f0 * t0.dot(f0)).normalized()
    p0 = f0.cross(t0)
    if p0.z > 0: p0 = -p0                       # palma para baixo no repouso
    return R0, f0, t0, p0

def rot_mao(lado, d, h, psi=0, sg=1):
    R0, f0, t0, p0 = frame_mao_rest(lado)
    t = Matrix.Rotation(math.radians(psi), 3, h) @ (-d * sg)   # polegar para as cerdas (pega de taco), inclinável
    p = -h                                       # palma virada para o cabo
    p = (p - t * p.dot(t)).normalized()
    s = 1.0 if f0.dot(t0.cross(p0)) > 0 else -1.0
    f = (t.cross(p) * s).normalized()
    A = Matrix((f, t, p)).transposed(); A0 = Matrix((f0, t0, p0)).transposed()
    Rw = A @ A0.inverted()
    return Rw @ R0, f

def lado_mao(d, v):
    v = Vector(v); v = (v - d * v.dot(d)); return v.normalized()

# ---------- corpo ----------
def rot_osso(n, Rw):                             # rotação de mundo → quaternion local (repouso)
    M = rest3(n)
    return (M.inverted() @ Rw.to_3x3() @ M).to_quaternion()

def pose_corpo(f, alvos):
    M, B, d = pose_vassoura(f)
    p, z, u = cerdas(f)
    ga = (p.x - 0.24) * 0.75                     # o tronco acompanha a vassoura (rad)
    lean = math.radians(LEAN + 3 * math.sin(2 * math.pi * f / 36))
    pb = ARM.pose.bones
    # quadril: desce e recua um pouco, gira com o tronco
    hip = pb["Hips"]; Mh = rest3("Hips")
    dz = -0.045 - 0.006 * math.cos(2 * math.pi * f / 36)
    hip.location = Mh.inverted() @ Vector((0, 0.02, dz))
    hip.rotation_quaternion = rot_osso("Hips", Matrix.Rotation(ga * 0.25, 3, "Z"))
    for n in ("Spine", "Spine1", "Spine2"):
        pb[n].rotation_quaternion = rot_osso(n, Matrix.Rotation(ga * 0.25, 3, "Z") @ Matrix.Rotation(lean / 3, 3, "X"))
    pb["Neck"].rotation_quaternion = rot_osso("Neck", Matrix.Rotation(ga * 0.15, 3, "Z") @ Matrix.Rotation(math.radians(6), 3, "X"))
    pb["Head"].rotation_quaternion = rot_osso("Head", Matrix.Rotation(math.radians(10), 3, "X"))
    # pés fixos no chão, joelhos para a frente
    for lado, xr in (("Left", -0.07), ("Right", 0.07)):
        alvos[lado + "pe"].location = head(lado + "Foot")
        alvos[lado + "joe"].location = L(xr * 1.6, 0.6, 0.45)
    # vassoura e mãos
    VAS.matrix_world = M
    pL, sL = no_cabo(B, d, ZL)
    pR, sR = no_cabo(B, d, ZR)
    for lado, P, hv, cot in (("Left", pL, lado_mao(d, (0.35, 1, 0.1)), L(-0.40, -0.05, 0.70)),
                              ("Right", pR, lado_mao(d, (-0.7, 1, -0.2)), L(0.45, 0.05, 0.50))):
        Rw, fdir = rot_mao(lado, d, hv)
        pulso = P + hv * (R_CABO + 0.018) - fdir * 0.048
        Mm = Rw.to_4x4(); Mm.translation = pulso
        alvos[lado + "mao"].matrix_world = Mm
        alvos[lado + "cot"].location = cot
    return M

# ---------- IK analítico (sem restrições): ombro→cotovelo→pulso / quadril→joelho→tornozelo ----------
IW = ARM.matrix_world.inverted()
def rest4(n): return D.bones[n].matrix_local.copy()
def hl(n): return D.bones[n].head_local.copy()

def doisossos(n1, n2, n3, alvo_w, polo_w, rot3_w=None):
    pb = ARM.pose.bones
    bpy.context.view_layer.update()
    T = IW @ alvo_w; Pp = IW @ polo_w
    S = pb[n1].head.copy()
    a = (hl(n2) - hl(n1)).length; b = (hl(n3) - hl(n2)).length
    v = T - S; c = min(v.length, a + b - 1e-4); u = v.normalized()
    cosA = max(-1, min(1, (a * a + c * c - b * b) / (2 * a * c))); sinA = math.sqrt(1 - cosA * cosA)
    n = (Pp - S); n = (n - u * n.dot(u)).normalized()
    E = S + u * a * cosA + n * a * sinA
    W = S + u * c
    # osso 1: gira a direção do repouso (pelo pai atual) até E−S
    par = pb[n1].parent
    Rpar = (par.matrix.to_3x3() @ D.bones[par.name].matrix_local.to_3x3().inverted()) if par else Matrix.Identity(3)
    r1 = Rpar @ (hl(n2) - hl(n1))
    R1 = r1.rotation_difference(E - S).to_matrix() @ Rpar
    M1 = (R1 @ rest4(n1).to_3x3()).to_4x4(); M1.translation = S
    pb[n1].matrix = M1; bpy.context.view_layer.update()
    r2 = R1 @ (hl(n3) - hl(n2))
    R2 = r2.rotation_difference(W - E).to_matrix() @ R1
    M2 = (R2 @ rest4(n2).to_3x3()).to_4x4(); M2.translation = pb[n2].head.copy()
    pb[n2].matrix = M2; bpy.context.view_layer.update()
    R3 = (IW.to_3x3() @ rot3_w) if rot3_w is not None else (R2 @ Matrix.Identity(3))
    M3 = (R3 @ (rest4(n3).to_3x3() if rot3_w is None else Matrix.Identity(3))).to_4x4(); M3.translation = pb[n3].head.copy()
    pb[n3].matrix = M3; bpy.context.view_layer.update()
    return (ARM.matrix_world @ pb[n3].head - alvo_w).length

ADV = 0.27                    # avanço por ciclo (2 varridas, um passo de cada pé) — o jogo leva o gari pela rota
PASSOS = (("Left", 18, 34), ("Right", 54, 70))   # cada pé dá o passo enquanto a vassoura volta
O0 = O.copy()
FWD = Vector((0, -1, 0))
def pe_em(lado, f):
    for l, a, b in PASSOS:
        if l == lado:
            t = 0.0 if f <= a else (1.0 if f >= b else ss((f - a) / (b - a)))
            return PES[lado] + FWD * (ADV * t) + Vector((0, 0, 0.035 * math.sin(math.pi * t)))
def pose_quadro(f):
    global O
    O = O0 + FWD * (ADV * f / N)
    pb = ARM.pose.bones
    for p in pb:
        p.rotation_quaternion = (1, 0, 0, 0); p.location = (0, 0, 0)
    M, B, d = pose_vassoura(f)
    p, z, u = cerdas(f)
    ga = (p.x - 0.24) * 0.75
    lean = math.radians(LEAN + 3 * math.sin(2 * math.pi * f / 36))
    Mh = rest3("Hips")
    dz = -0.034 - 0.005 * math.cos(2 * math.pi * f / 36)
    lado_apoio = 0.012 * math.sin(2 * math.pi * f / N)          # o peso passa para o pé de apoio
    pb["Hips"].location = Mh.inverted() @ (Vector((lado_apoio, 0.035, dz)) + FWD * (ADV * f / N))
    pb["Hips"].rotation_quaternion = rot_osso("Hips", Matrix.Rotation(ga * 0.25, 3, "Z"))
    for n in ("Spine", "Spine1", "Spine2"):
        pb[n].rotation_quaternion = rot_osso(n, Matrix.Rotation(ga * 0.25, 3, "Z") @ Matrix.Rotation(lean / 3, 3, "X"))
    pb["Neck"].rotation_quaternion = rot_osso("Neck", Matrix.Rotation(ga * 0.15, 3, "Z") @ Matrix.Rotation(math.radians(6), 3, "X"))
    pb["Head"].rotation_quaternion = rot_osso("Head", Matrix.Rotation(math.radians(10), 3, "X"))
    erros = {}
    for lado, xr in (("Left", -0.07), ("Right", 0.07)):
        pe = pe_em(lado, f)
        erros["pe" + lado] = doisossos(lado + "UpLeg", lado + "Leg", lado + "Foot", pe, L(xr * 1.6, 0.6, 0.45), rest3(lado + "Foot"))
        if BIO is not None:                      # pé de trás: o calcanhar sobe (gira na ponta) até o tornozelo ficar humano
            th = 0
            while BIO.medir()[lado + "_tornozelo"] < -17 and th < 45:
                th += 3
                R = Matrix.Rotation(math.radians(th), 3, "X")
                ponta = ARM.matrix_world @ D.bones[lado + "ToeBase"].head_local + (pe - PES[lado])
                alvo = ponta + R @ (pe - ponta)
                erros["pe" + lado] = doisossos(lado + "UpLeg", lado + "Leg", lado + "Foot", alvo, L(xr * 1.6, 0.6, 0.45), R @ rest3(lado + "Foot"))
                ARM.pose.bones[lado + "ToeBase"].rotation_quaternion = rot_osso(lado + "ToeBase", Matrix.Rotation(math.radians(-th), 3, "X"))
                bpy.context.view_layer.update()
    VAS.matrix_world = M
    pL, sL = no_cabo(B, d, ZL); pR, sR = no_cabo(B, d, ZR)
    for lado, P, cot in (("Left", pL, L(-0.60, 0.0, 0.80)), ("Right", pR, L(0.60, 0.05, 0.50))):
        G = PEGA[lado]; pl = Vector(G["ponto_local"]); al = Vector(G["eixo_local"]).normalized()
        melhor = None
        for sg in ((FIXO[lado][0],) if lado in FIXO else (1, -1)):
            Rb = al.rotation_difference(d * sg).to_matrix()
            for phi in ((FIXO[lado][1],) if lado in FIXO else range(0, 360, 5)):
                Rw = Matrix.Rotation(math.radians(phi), 3, d) @ Rb
                pulso = P - Rw @ pl
                err = doisossos(lado + "Arm", lado + "ForeArm", lado + "Hand", pulso, cot, Rw)
                pb = ARM.pose.bones
                fa = (pb[lado + "Hand"].head - pb[lado + "ForeArm"].head).normalized()
                yh = pb[lado + "Hand"].matrix.to_3x3().col[1].normalized()
                dobra = math.degrees(fa.angle(yh))
                tw, _ = torcao(lado)
                custo = err * 3000 + 0.6 * tw * tw + 0.5 * dobra * dobra + (0 if abs(tw) < 60 else 5000) + (0 if dobra < 45 else 5000)
                if melhor is None or custo < melhor[0]: melhor = (custo, sg, phi, err, round(tw), round(dobra))
        Rw = Matrix.Rotation(math.radians(melhor[2]), 3, d) @ (al.rotation_difference(d * melhor[1]).to_matrix())
        erros["mao" + lado] = doisossos(lado + "Arm", lado + "ForeArm", lado + "Hand", P - Rw @ pl, cot, Rw)
        ESC[lado] = melhor[1:]
        TOR[lado] = distribuir_torcao(lado)
        for n, q in G["ded"].items():
            ARM.pose.bones[n].rotation_quaternion = q
        bpy.context.view_layer.update()
    return erros

import json
PEGA = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_29-10\gari\novo_varrer\pega_cabo.json"))
FIXO = {}
BIO = None
DED = {}
TOR = {}
ESC = {}
PES = {l: ARM.matrix_world @ D.bones[l + "Foot"].head_local for l in ("Left", "Right")}

# ---------- torção do antebraço: medida em volta do eixo do antebraço, relativa ao repouso; distribuída nos Twist ----------
def _perp(v, a): v = v - a * v.dot(a); return v.normalized()
def torcao(lado):
    pb = ARM.pose.bones
    a = (pb[lado + "Hand"].head - pb[lado + "ForeArm"].head).normalized()
    Rf = pb[lado + "ForeArm"].matrix.to_3x3(); Rh = pb[lado + "Hand"].matrix.to_3x3()
    # mesma referência do repouso: no repouso mão e antebraço têm eixos X quase iguais
    xf = _perp(Rf.col[0], a); xh0 = Rh.col[0]
    # tira da mão a flexão/desvio (gira o eixo da mão de volta ao eixo do antebraço)
    yh = Rh.col[1].normalized(); q = yh.rotation_difference(a)
    xh = _perp(q @ xh0, a)
    ang = math.degrees(math.atan2(xf.cross(xh).dot(a), xf.dot(xh)))
    return ang, a
def distribuir_torcao(lado):
    ang, a = torcao(lado)
    pb = ARM.pose.bones
    for i, k in ((1, 0.25), (2, 0.5), (3, 0.75)):
        b = pb[f"{lado}ForeArmTwist{i}Bind"]
        b.rotation_quaternion = Quaternion((0, 1, 0), math.radians(ang * k))
    bpy.context.view_layer.update()
    # confere o sentido: o Twist3 tem que ficar entre o antebraço e a mão
    b = pb[f"{lado}ForeArmTwist3Bind"]
    xf = _perp(pb[lado + "ForeArm"].matrix.to_3x3().col[0], a); xt = _perp(b.matrix.to_3x3().col[0], a)
    at = math.degrees(math.atan2(xf.cross(xt).dot(a), xf.dot(xt)))
    if abs(at - ang * 0.75) > abs(-at - ang * 0.75):
        for i, k in ((1, 0.25), (2, 0.5), (3, 0.75)):
            pb[f"{lado}ForeArmTwist{i}Bind"].rotation_quaternion = Quaternion((0, 1, 0), math.radians(-ang * k))
        bpy.context.view_layer.update()
    return ang

# ---------- dedos fechados no cabo: cada dedo dobra até a ponta encostar (espessura do dedo ~8 mm) ----------
DEDOS = ("Index", "Middle", "Ring", "Pinky", "Thumb")
ESP = {"Index": 0.0085, "Middle": 0.0085, "Ring": 0.008, "Pinky": 0.007, "Thumb": 0.009}
SINAL = {}
def dist_eixo(pw, B, d):
    w = pw - B; return (w - d * w.dot(d)).length
def ponta(lado, dd):
    pb = ARM.pose.bones[f"{lado}Hand{dd}3"]; return ARM.matrix_world @ pb.tail
def dobrar(lado, dd, ang):
    for i, k in ((1, 0.8), (2, 1.0), (3, 0.7)) if dd != "Thumb" else ((1, 0.3), (2, 0.8), (3, 0.6)):
        ARM.pose.bones[f"{lado}Hand{dd}{i}"].rotation_quaternion = Quaternion((1, 0, 0), math.radians(ang * k))
def fechar_dedos(lado, B, d):
    out = {}
    for dd in DEDOS:
        alvo = R_CABO + ESP[dd]
        key = lado + dd
        if key not in SINAL:
            dobrar(lado, dd, 30); bpy.context.view_layer.update(); a = dist_eixo(ponta(lado, dd), B, d)
            dobrar(lado, dd, -30); bpy.context.view_layer.update(); b = dist_eixo(ponta(lado, dd), B, d)
            SINAL[key] = 1 if a < b else -1
        melhor = (9, 0)
        for ang in range(0, 101, 4):
            dobrar(lado, dd, ang * SINAL[key]); bpy.context.view_layer.update()
            e = abs(dist_eixo(ponta(lado, dd), B, d) - alvo)
            if e < melhor[0]: melhor = (e, ang)
        dobrar(lado, dd, melhor[1] * SINAL[key])
        out[dd] = (melhor[1], round(melhor[0] * 1000, 1))
    bpy.context.view_layer.update()
    return out

def gravar():
    for nome in ("gari_varrer", "gari_varrer_vassoura"):
        a = bpy.data.actions.get(nome)
        if a: bpy.data.actions.remove(a)
    act = bpy.data.actions.new("gari_varrer"); act.use_fake_user = True
    va = bpy.data.actions.new("gari_varrer_vassoura"); va.use_fake_user = True
    ARM.animation_data.action = act
    VAS.animation_data_create(); VAS.animation_data.action = va; VAS.rotation_mode = "QUATERNION"
    global BIO
    pior = {}
    FIXO.clear(); FIXO.update({"Left": (-1, 180), "Right": (1, 215)})
    ARM.animation_data.action = None
    for p in ARM.pose.bones: p.rotation_quaternion = (1, 0, 0, 0); p.location = (0, 0, 0)
    bpy.context.view_layer.update()
    exec(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read(), globals())
    BIO = Biomecanica(ARM)   # pega fixa (a mesma em que os dedos foram fechados no cabo)
    ARM.animation_data.action = act
    for f in range(N + 1):
        bpy.context.scene.frame_set(f)
        e = pose_quadro(f)
        for k, v in e.items(): pior[k] = max(pior.get(k, 0), v)
        for p in ARM.pose.bones:
            p.keyframe_insert("rotation_quaternion", frame=f)
            if p.name == "Hips": p.keyframe_insert("location", frame=f)
        for c in ("location", "rotation_quaternion", "scale"): VAS.keyframe_insert(c, frame=f)
    s = bpy.context.scene; s.frame_start = 0; s.frame_end = N - 1
    return {k: round(v * 1000, 1) for k, v in pior.items()}

def cabo_x_corpo(quadros):
    # corpo inteiro (menos mãos) contra o cilindro do cabo: folga mínima em mm (negativo = dentro)
    import re
    C = bpy.data.objects["Default"]
    nomes = {g.index: g.name for g in C.vertex_groups}
    maos = set()
    for v in C.data.vertices:
        if v.groups:
            g = max(v.groups, key=lambda x: x.weight)
            if "Hand" in nomes[g.group]: maos.add(v.index)
    pior = (9, None, None)
    for f in quadros:
        bpy.context.scene.frame_set(f)
        dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
        B = VAS.matrix_world.translation.copy(); d = VAS.matrix_world.to_3x3().col[2].normalized()
        comp = 1.5 * ESC_VAS
        for v in me.vertices:
            if v.index in maos: continue
            p = M @ v.co; w = p - B; s_ = w.dot(d)
            if s_ < 0.25 or s_ > comp: continue
            fol = (w - d * s_).length - R_CABO
            if fol < pior[0]: pior = (fol, f, v.index)
        C.evaluated_get(dg).to_mesh_clear()
    return round(pior[0] * 1000, 1), pior[1]

def mao_x_cabo(quadros):
    C = bpy.data.objects["Default"]; nomes = {g.index: g.name for g in C.vertex_groups}
    maos = {}
    for v in C.data.vertices:
        if v.groups:
            g = max(v.groups, key=lambda x: x.weight); n = nomes[g.group]
            if "Hand" in n: maos[v.index] = n
    pior = (9, None, None); contato = {}
    for f in quadros:
        bpy.context.scene.frame_set(f)
        dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
        B = VAS.matrix_world.translation.copy(); d = VAS.matrix_world.to_3x3().col[2].normalized()
        mL = {"Left": 9, "Right": 9}
        for i, n in maos.items():
            p = M @ me.vertices[i].co; w = p - B; s_ = w.dot(d)
            if s_ < 0.25: continue
            fol = (w - d * s_).length - R_CABO
            lado = "Left" if n.startswith("Left") else "Right"
            mL[lado] = min(mL[lado], fol)
            if fol < pior[0]: pior = (fol, f, n)
        contato[f] = {k: round(v * 1000, 1) for k, v in mL.items()}
        C.evaluated_get(dg).to_mesh_clear()
    return round(pior[0] * 1000, 1), pior[1], pior[2], max(max(v.values()) for v in contato.values())

def vassoura_x_pernas(quadros):
    C = bpy.data.objects["Default"]; nomes = {g.index: g.name for g in C.vertex_groups}
    pes = [v.index for v in C.data.vertices if v.groups and any(k in nomes[max(v.groups, key=lambda x: x.weight).group] for k in ("Foot", "Toe", "Leg"))]
    pior = (9, None)
    for f in quadros:
        bpy.context.scene.frame_set(f)
        dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh(); M = C.matrix_world; Vi = VAS.matrix_world.inverted()
        for i in pes:
            p = Vi @ (M @ me.vertices[i].co)
            if p.z < 0.30:
                fol = max(abs(p.x) - 0.207, abs(p.y) - 0.037, p.z - 0.237) * ESC_VAS
                if fol < pior[0]: pior = (fol, f)
        C.evaluated_get(dg).to_mesh_clear()
    return round(pior[0] * 1000, 1), pior[1]

# ---------- andar com a vassoura: pernas/quadril/tronco do andar_natural do jogo + a mesma pega no cabo ----------
NA = 76
BASE_ANDAR = "andar_jeito_1_APROVADA"   # caminhada aprovada (lote GTA4, 18/10), no lugar
def amostrar_acao(nome, f):
    act = bpy.data.actions[nome]
    ARM.animation_data.action = act
    try:
        if act.slots: ARM.animation_data.action_slot = act.slots[0]
    except Exception: pass
    bpy.context.scene.frame_set(f); bpy.context.view_layer.update()
    pose = {p.name: (p.rotation_quaternion.copy(), p.location.copy()) for p in ARM.pose.bones}
    ARM.animation_data.action = None
    return pose

HIP_MEDIO = 0.695
AB, AT, AZ = (0.24, 0.26, 0.10), (-0.06, 0.20, 1.00), (1.02, 0.93)   # andar: cerdas, topo do cabo, alturas das mãos
BRACO = ("Shoulder", "Arm", "ForeArm", "Hand")
def pose_andar(f):
    pb = ARM.pose.bones
    base = amostrar_acao(BASE_ANDAR, f % NA)
    for p in pb:
        q, l = base[p.name]
        if any(p.name.startswith(s + b) for s in ("Left", "Right") for b in BRACO):
            p.rotation_quaternion = (1, 0, 0, 0); p.location = (0, 0, 0)
        else:
            p.rotation_quaternion = q; p.location = l
    bpy.context.view_layer.update()
    hip = ARM.matrix_world @ pb["Hips"].head
    Of = O.copy()                                            # caminhada no lugar: o jogo move o gari pela rota
    def Lf(xr, yf, z): return Of + Vector((-xr, -yf, z))
    bob = hip.z - HIP_MEDIO
    B = Lf(AB[0], AB[1], AB[2] + bob)                       # cerdas acima do chão, à frente e à direita
    T = Lf(AT[0], AT[1], AT[2] + bob)
    d = (T - B).normalized()
    fwd = Vector((0, -1, 0)); x = (fwd - d * fwd.dot(d)).normalized(); y = d.cross(x)
    M = (Matrix((x, y, d)).transposed() @ Matrix.Diagonal((ESC_VAS,) * 3)).to_4x4(); M.translation = B
    VAS.matrix_world = M
    erros = {}
    pL, _ = no_cabo(B, d, AZ[0] + bob); pR, _ = no_cabo(B, d, AZ[1] + bob)
    for lado, P, cot in (("Left", pL, Lf(-0.60, 0.0, 0.80)), ("Right", pR, Lf(0.60, 0.05, 0.50))):
        G = PEGA[lado]; pl = Vector(G["ponto_local"]); al = Vector(G["eixo_local"]).normalized()
        sg, phi = FIXO[lado]
        Rw = Matrix.Rotation(math.radians(phi), 3, d) @ (al.rotation_difference(d * sg).to_matrix())
        erros["mao" + lado] = doisossos(lado + "Arm", lado + "ForeArm", lado + "Hand", P - Rw @ pl, cot, Rw)
        TOR[lado] = distribuir_torcao(lado)
        for n, q in G["ded"].items(): pb[n].rotation_quaternion = q
        bpy.context.view_layer.update()
    return erros

def gravar_andar():
    for nome in ("gari_andar_vassoura", "gari_andar_vassoura_obj"):
        a = bpy.data.actions.get(nome)
        if a: bpy.data.actions.remove(a)
    FIXO.clear(); FIXO.update({"Left": (-1, 180), "Right": (1, 215)})
    act = bpy.data.actions.new("gari_andar_vassoura"); act.use_fake_user = True
    va = bpy.data.actions.new("gari_andar_vassoura_obj"); va.use_fake_user = True
    poses = []
    pior = {}
    for f in range(NA + 1):
        e = pose_andar(f)
        for k, v in e.items(): pior[k] = max(pior.get(k, 0), v)
        poses.append(({p.name: (p.rotation_quaternion.copy(), p.location.copy()) for p in ARM.pose.bones}, VAS.matrix_world.copy()))
    ARM.animation_data.action = act; VAS.animation_data.action = va
    for f, (ps, Mv) in enumerate(poses):
        bpy.context.scene.frame_set(f)
        for p in ARM.pose.bones:
            p.rotation_quaternion, p.location = ps[p.name]
            p.keyframe_insert("rotation_quaternion", frame=f)
            if p.name == "Hips": p.keyframe_insert("location", frame=f)
        VAS.matrix_world = Mv
        for c in ("location", "rotation_quaternion", "scale"): VAS.keyframe_insert(c, frame=f)
    s = bpy.context.scene; s.frame_start = 0; s.frame_end = NA - 1
    return {k: round(v * 1000, 1) for k, v in pior.items()}

# ---------- trocas varrer ↔ andar: corpo e vassoura misturados, MÃOS recalculadas no cabo em cada quadro ----------
NT = 10
def estado(acao, acao_v, f):
    a = bpy.data.actions[acao]; ARM.animation_data.action = a; ARM.animation_data.action_slot = a.slots[0]
    va = bpy.data.actions[acao_v]; VAS.animation_data.action = va; VAS.animation_data.action_slot = va.slots[0]
    bpy.context.scene.frame_set(f); bpy.context.view_layer.update()
    ps = {p.name: (p.rotation_quaternion.copy(), p.location.copy()) for p in ARM.pose.bones}
    Mv = VAS.matrix_world.copy(); B = Mv.translation.copy(); d = Mv.to_3x3().col[2].normalized()
    s = {}
    for l in ("Left", "Right"):
        g = (ARM.matrix_world @ ARM.pose.bones[l + "Hand"].matrix) @ Vector(PEGA[l]["ponto_local"])
        s[l] = (g - B).dot(d)
    ARM.animation_data.action = None; VAS.animation_data.action = None
    return ps, Mv, s

def _mixM(m1, m2, t):
    l = m1.translation.lerp(m2.translation, t); q = m1.to_quaternion().slerp(m2.to_quaternion(), t); sc_ = m1.to_scale()
    M = (q.to_matrix() @ Matrix.Diagonal(sc_)).to_4x4(); M.translation = l; return M

_PES_V = None
def sola_min(lado):
    global _PES_V
    C = bpy.data.objects["Default"]
    if _PES_V is None:
        GN = {g.index: g.name for g in C.vertex_groups}; _PES_V = {"Left": [], "Right": []}
        for v in C.data.vertices:
            if v.groups:
                n = GN[max(v.groups, key=lambda x: x.weight).group]
                for l in _PES_V:
                    if n.startswith(l) and ("Foot" in n or "Toe" in n): _PES_V[l].append(v.index)
    dg = bpy.context.evaluated_depsgraph_get(); ev = C.evaluated_get(dg); me = ev.to_mesh(); M = C.matrix_world
    z = min((M @ me.vertices[i].co).z for i in _PES_V[lado]); ev.to_mesh_clear(); return z

def gravar_troca(nome, ea, eb):
    FIXO.clear(); FIXO.update({"Left": (-1, 180), "Right": (1, 215)})
    for n in (nome, nome + "_vassoura"):
        a = bpy.data.actions.get(n)
        if a: bpy.data.actions.remove(a)
    poses = []; pior = 0
    polos = {"Left": L(-0.60, 0.0, 0.80), "Right": L(0.60, 0.05, 0.50)}
    for j in range(NT):
        t = ss((j + 1) / (NT + 1))
        pa, Ma, sa = ea; pb_, Mb, sb = eb
        for p in ARM.pose.bones:
            q = pa[p.name][0].slerp(pb_[p.name][0], t); l = pa[p.name][1].lerp(pb_[p.name][1], t)
            p.rotation_quaternion = q; p.location = l
        M = _mixM(Ma, Mb, t); VAS.matrix_world = M; bpy.context.view_layer.update()
        # pés: a mistura pode afundar a sola — sobe o tornozelo o necessário (IK da perna), pé com a mesma rotação
        for lado, xr in (("Left", -0.07), ("Right", 0.07)):
            zp = sola_min(lado)
            if zp < 0:
                pf = ARM.pose.bones[lado + "Foot"]
                Rf = (ARM.matrix_world @ pf.matrix).to_3x3()
                alvo = ARM.matrix_world @ pf.head + Vector((0, 0, -zp + 0.0005))
                doisossos(lado + "UpLeg", lado + "Leg", lado + "Foot", alvo, L(xr * 1.6, 0.6, 0.45), Rf)
        B = M.translation.copy(); d = M.to_3x3().col[2].normalized()
        for lado in ("Left", "Right"):
            G = PEGA[lado]; pl = Vector(G["ponto_local"]); al = Vector(G["eixo_local"]).normalized()
            sg, phi = FIXO[lado]
            Rw = Matrix.Rotation(math.radians(phi), 3, d) @ (al.rotation_difference(d * sg).to_matrix())
            P = B + d * (sa[lado] + (sb[lado] - sa[lado]) * t)
            e = doisossos(lado + "Arm", lado + "ForeArm", lado + "Hand", P - Rw @ pl, polos[lado], Rw)
            pior = max(pior, e)
            distribuir_torcao(lado)
            for n, q in G["ded"].items(): ARM.pose.bones[n].rotation_quaternion = q
            bpy.context.view_layer.update()
        poses.append(({p.name: (p.rotation_quaternion.copy(), p.location.copy()) for p in ARM.pose.bones}, VAS.matrix_world.copy()))
    act = bpy.data.actions.new(nome); act.use_fake_user = True
    va = bpy.data.actions.new(nome + "_vassoura"); va.use_fake_user = True
    ARM.animation_data.action = act; VAS.animation_data.action = va
    for f, (ps, Mv) in enumerate(poses):
        bpy.context.scene.frame_set(f)
        for p in ARM.pose.bones:
            p.rotation_quaternion, p.location = ps[p.name]
            p.keyframe_insert("rotation_quaternion", frame=f)
            if p.name == "Hips": p.keyframe_insert("location", frame=f)
        VAS.matrix_world = Mv
        for c in ("location", "rotation_quaternion", "scale"): VAS.keyframe_insert(c, frame=f)
    return round(pior * 1000, 1)

V_ANDAR = 0.839 / 76          # m/quadro (recuo do pé de apoio na caminhada aprovada)
def montar_previa():
    seq = [("gari_varrer", 72, 0), ("gari_varrer_para_andar", NT, 0.5), ("gari_andar_vassoura", 76, 1),
           ("gari_andar_para_varrer", NT, 0.5), ("gari_varrer", 72, 0)]
    poses = []; dl = 0
    for nm, n, mv in seq:
        for f in range(n):
            a = bpy.data.actions[nm]; ARM.animation_data.action = a; ARM.animation_data.action_slot = a.slots[0]
            vn = nm + "_vassoura" if nm != "gari_andar_vassoura" else "gari_andar_vassoura_obj"
            va = bpy.data.actions[vn]; VAS.animation_data.action = va; VAS.animation_data.action_slot = va.slots[0]
            bpy.context.scene.frame_set(f); dl += V_ANDAR * mv
            poses.append(({p.name: (p.rotation_quaternion.copy(), p.location.copy()) for p in ARM.pose.bones}, VAS.matrix_world.copy(), dl))
    for nm in ("PREVIA_gari", "PREVIA_gari_vassoura"):
        x = bpy.data.actions.get(nm)
        if x: bpy.data.actions.remove(x)
    pa = bpy.data.actions.new("PREVIA_gari"); pv = bpy.data.actions.new("PREVIA_gari_vassoura")
    ARM.animation_data.action = pa; VAS.animation_data.action = pv
    for i, (ps, Mv, d_) in enumerate(poses):
        off = Vector((0, -d_, 0)); ARM.location = O + off; ARM.keyframe_insert("location", frame=i)
        for p in ARM.pose.bones:
            p.rotation_quaternion, p.location = ps[p.name]; p.keyframe_insert("rotation_quaternion", frame=i)
            if p.name == "Hips": p.keyframe_insert("location", frame=i)
        M = Mv.copy(); M.translation = M.translation + off; VAS.matrix_world = M
        for c in ("location", "rotation_quaternion", "scale"): VAS.keyframe_insert(c, frame=i)
    sc = bpy.context.scene; sc.frame_start = 0; sc.frame_end = len(poses) - 1; sc.frame_set(0)
    return len(poses)

def montar_previa_rota(n_varrer=3, n_volta=2):
    # trecho de varrer (n ciclos andando e varrendo), troca, andar com a vassoura (1 ciclo), troca, varrer de novo
    seq = [("gari_varrer", N, "v")] * n_varrer + [("gari_varrer_para_andar", NT, "t"), ("gari_andar_vassoura", NA, "a"),
           ("gari_andar_para_varrer", NT, "t")] + [("gari_varrer", N, "v")] * n_volta
    poses = []; base = 0.0
    for nm, n, k in seq:
        for f in range(n):
            a = bpy.data.actions[nm]; ARM.animation_data.action = a; ARM.animation_data.action_slot = a.slots[0]
            vn = nm + "_vassoura" if nm != "gari_andar_vassoura" else "gari_andar_vassoura_obj"
            va = bpy.data.actions[vn]; VAS.animation_data.action = va; VAS.animation_data.action_slot = va.slots[0]
            bpy.context.scene.frame_set(f)
            off = base + (V_ANDAR * f if k == "a" else (V_ANDAR * 0.5 * f if k == "t" else 0.0))
            poses.append(({p.name: (p.rotation_quaternion.copy(), p.location.copy()) for p in ARM.pose.bones}, VAS.matrix_world.copy(), off))
        base += ADV if k == "v" else (V_ANDAR * n if k == "a" else V_ANDAR * 0.5 * n)
    for nm in ("PREVIA_gari", "PREVIA_gari_vassoura"):
        x = bpy.data.actions.get(nm)
        if x: bpy.data.actions.remove(x)
    pa = bpy.data.actions.new("PREVIA_gari"); pv = bpy.data.actions.new("PREVIA_gari_vassoura")
    ARM.animation_data.action = pa; VAS.animation_data.action = pv
    for i, (ps, Mv, d_) in enumerate(poses):
        off = FWD * d_; ARM.location = O0 + off; ARM.keyframe_insert("location", frame=i)
        for p in ARM.pose.bones:
            p.rotation_quaternion, p.location = ps[p.name]; p.keyframe_insert("rotation_quaternion", frame=i)
            if p.name == "Hips": p.keyframe_insert("location", frame=i)
        M = Mv.copy(); M.translation = M.translation + off; VAS.matrix_world = M
        for c in ("location", "rotation_quaternion", "scale"): VAS.keyframe_insert(c, frame=i)
    sc = bpy.context.scene; sc.frame_start = 0; sc.frame_end = len(poses) - 1; sc.frame_set(0)
    # mureta de referência (só para ver; não é exportada): face a 0,62 m à direita do caminho
    m = bpy.data.objects.get("mureta_ref")
    if m is None:
        bpy.ops.mesh.primitive_cube_add(size=1)
        m = bpy.context.active_object; m.name = "mureta_ref"
    m.scale = (0.20, base + 2.0, 0.50)
    m.location = (O0.x - 0.62 - 0.10, O0.y - base / 2, 0.25)
    return len(poses), round(base, 2)
