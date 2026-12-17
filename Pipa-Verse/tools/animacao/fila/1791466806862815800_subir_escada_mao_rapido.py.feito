# Subir escada de agarrar (escada vertical de vergalhão, 01/10/2026).
# Padrão diagonal (o mais comum em escada vertical): mão direita + pé esquerdo sobem juntos (a mão um pouco antes),
# depois mão esquerda + pé direito. Cada membro sobe 2 degraus (2 x 25 cm) por ciclo de 1,2 s; sempre 3 apoios.
# Pé apoia com a bola no degrau (calcanhar livre, gira na bola se precisar alcançar); joelhos para fora para não
# bater na escada; tronco perto da escada, quadril ~34 cm atrás dos degraus; mãos fechadas no degrau por cima.
# 08/10: VERSÃO ACELERADA (Shift) derivada da subida aprovada: mesmo padrão diagonal, mesma pegada e pés na bola,
# ciclo de 0,6 s (metade), membros mais sobrepostos (a mão sai antes do pé chegar), mais impulso no quadril, tronco mais
# colado e cabeça olhando para cima. Grava SÓ a ação "subir_escada_mao_rapido"; a _APROVADA não é tocada.
import bpy, math, bmesh
from mathutils import Vector, Matrix, Quaternion
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
NOME = "subir_escada_mao_rapido"
R, N = 0.25, 19                 # degrau a cada 25 cm; 18 intervalos a 30 fps = 0,6 s por ciclo (sobe 0,5 m)
DL = 0.34                       # quadril -> plano dos degraus (horizontal)
U = Vector((0, 0, 1))
def upd(): bpy.context.view_layer.update()
def Wm(b): return G.matrix_world @ G.pose.bones[b].matrix
def P(b): return Wm(b).translation.copy()
def setW(b, M): G.pose.bones[b].matrix = G.matrix_world.inverted() @ M; upd()
def rotW(b, q):
    M = Wm(b); p = M.translation.copy(); setW(b, Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p) @ M)
def ik2(a, b, c, alvo, polo):
    A, B, C = P(a), P(b), P(c); la = (B - A).length; lb = (C - B).length
    d = alvo - A; dist = min(d.length, (la + lb) * 0.999); n = d.normalized()
    ca = max(-1, min(1, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    rotW(a, (B - A).rotation_difference(n * la * ca + pp * la * sa)); B, C = P(b), P(c); rotW(b, (C - B).rotation_difference(A + n * dist - B))
    return (P(c) - alvo).length
def lerp(a, b, x): return a + (b - a) * x
def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
def catmull(p0, p1, p2, p3, u):
    u2 = u * u; u3 = u2 * u
    return 0.5 * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u2 + (-p0 + 3 * p1 - 3 * p2 + p3) * u3)
def curva(pts, u):
    n = len(pts) - 1; x = min(n - 1e-6, max(0.0, u * n)); i = int(x); k = x - i
    p = [pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(n, i + 2)]]
    return catmull(p[0], p[1], p[2], p[3], k)
def perfil(pts, u):
    n = len(pts) - 1; x = min(n - 1e-6, max(0.0, u * n)); i = int(x); return lerp(pts[i], pts[i + 1], ss(x - i))

# ---- repouso e medidas
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
O = G.matrix_world.translation.copy(); O.z = 0.0
F = (P("LeftToeBase") - P("LeftFoot")); F.z = 0; F.normalize()
L = (P("LeftUpLeg") - P("RightUpLeg")); L.z = 0; L.normalize()
EIXO = F.cross(U).normalized()
RF = {l: Wm(l + "Foot").to_3x3().normalized() for l in ("Left", "Right")}
LEG = (P("LeftLeg") - P("LeftUpLeg")).length + (P("LeftFoot") - P("LeftLeg")).length
H_ANK = P("LeftFoot").z - O.z; D_BOLA = (P("LeftToeBase") - P("LeftFoot")).dot(F)
ANG0 = math.degrees((P("LeftFoot") - P("LeftLeg")).normalized().angle(F))
ANK_DA_BOLA = -F * D_BOLA + U * (H_ANK - 0.014)
SIDE = {"Left": 0.085, "Right": -0.085}
MAO = {"Left": 0.12, "Right": -0.12}
HIP0 = R + 0.655                 # altura do quadril em t=0 (pé esquerdo no degrau 1 quase esticado)

def degrau(k): return O + F * DL + U * (k * R)          # centro do degrau k (k=1 a 25 cm do chão)
def bola(l, k): return degrau(k) - F * 0.005 + L * SIDE[l] + U * (0.015 + 0.014)
def tornozelo_pitch(b, p): return b + Quaternion(EIXO, math.radians(-p)) @ ANK_DA_BOLA
def punho(l, k): return degrau(k) - F * 0.05 + U * 0.02 + L * MAO[l]

# ---- fases (t do ciclo): (início do voo, fim do voo, degrau de saída em t=0)
PE = {"Left": (0.04, 0.44, 1), "Right": (0.54, 0.94, 2)}
MAOS = {"Right": (0.00, 0.36, 5), "Left": (0.50, 0.86, 6)}
def estado(fases, l, t):
    v0, v1, k0 = fases[l]
    if t < v0: return None, k0, k0
    if t < v1: return (t - v0) / (v1 - v0), k0, k0 + 2
    return None, k0 + 2, k0 + 2
def hip_z(t): return O.z + HIP0 + 2 * R * t + 0.022 * math.sin(2 * math.pi * 2 * t - 1.2)
def hip_lado(t): return 0.026 * math.sin(2 * math.pi * t - 0.6)      # bacia vai para o lado do pé de apoio

# ---- mão: eixo dos dedos (Y do osso) e lado da palma medidos no repouso
DEDOS = ("Index", "Middle", "Ring", "Pinky")
OFF = {}; PALMA = {}
for l in ("Left", "Right"):
    Mh0 = Wm(l + "Hand"); inv = Mh0.inverted()
    OFF[l] = Mh0.to_3x3().normalized().inverted() @ (P(l + "HandMiddle1") - Mh0.translation)   # punho -> nó do dedo médio, no espaço da mão
    pb = G.pose.bones[l + "HandMiddle1"]; pb.rotation_mode = 'XYZ'
    ponta0 = inv @ (G.matrix_world @ G.pose.bones[l + "HandMiddle3"].tail)
    pb.rotation_euler = (0.7, 0, 0); upd()
    ponta1 = inv @ (G.matrix_world @ G.pose.bones[l + "HandMiddle3"].tail)
    pb.rotation_euler = (0, 0, 0); upd()
    d = (ponta1 - ponta0); d.y = 0.0; PALMA[l] = d.normalized()            # a palma fica do lado para onde os dedos dobram
def quadro_mao(l, y_t, p_t):
    yl = Vector((0, 1, 0)); pl = PALMA[l]
    pt = (p_t - y_t * p_t.dot(y_t)).normalized()
    Bl = Matrix((yl, pl, yl.cross(pl))).transposed(); Bt = Matrix((y_t, pt, y_t.cross(pt))).transposed()
    return Bt @ Bl.inverted()
RAIO = 0.015
def dist_eixo(p, c):
    v = p - c; return (v - L * v.dot(L)).length
def junta(l, k):                                     # nó dos dedos: atrás e um pouco acima do vergalhão
    return degrau(k) + L * MAO[l] - F * (RAIO + 0.021) + U * 0.016
ABERTO = [0, 10, 12, 8]
def envolver(l, c, fecha):
    # polegar: o ângulo (base e meio) que deixa todas as juntas fora do vergalhão e o mais perto dele
    pts = lambda: [G.matrix_world @ G.pose.bones[f"{l}HandThumb2"].head, G.matrix_world @ G.pose.bones[f"{l}HandThumb3"].head,
                   G.matrix_world @ G.pose.bones[f"{l}HandThumb3"].tail]
    t1, t2, t3 = (G.pose.bones[f"{l}HandThumb{k}"] for k in (1, 2, 3))
    for pb in (t1, t2, t3): pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
    melhor = None
    for a1 in range(-50, 61, 5):
        for a2 in range(0, 51, 10):
            t1.rotation_euler = (math.radians(a1), 0, 0); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0); upd()
            ds = [dist_eixo(p, c) for p in pts()]
            if min(ds) < RAIO + 0.015: continue
            nota = sum(ds)
            if melhor is None or nota < melhor[0]: melhor = (nota, a1, a2)
    a1, a2 = (melhor[1], melhor[2]) if melhor else (0, 0)
    t1.rotation_euler = (math.radians(a1), 0, 0); t2.rotation_euler = (math.radians(a2), 0, 0)   # polegar sempre fora da barra
    t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0); upd()
    for d in DEDOS:
        lim = [0, 95, 100, 80]
        for k in (1, 2, 3):
            pb = G.pose.bones.get(f"{l}Hand{d}{k}"); pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
        upd()
        for k in (1, 2, 3):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]
            prox = (lambda: G.matrix_world @ G.pose.bones[f"{l}Hand{d}{k + 1}"].head) if k < 3 else (lambda: G.matrix_world @ G.pose.bones[f"{l}Hand{d}3"].tail)
            ang = 0.0
            while ang < lim[k]:
                if dist_eixo(prox(), c) <= RAIO + 0.017: break
                ang += 3.0; pb.rotation_euler = (math.radians(ang), 0, 0); upd()
            final = ang * fecha + ABERTO[k] * (1 - fecha)
            pb.rotation_euler = (math.radians(final), 0, 0); upd()
def folga_dedos(l, c):                               # menor distância das juntas dos dedos à superfície do vergalhão
    m = 9.0
    for d in DEDOS:
        for k in (2, 3):
            m = min(m, dist_eixo(G.matrix_world @ G.pose.bones[f"{l}Hand{d}{k}"].head, c) - RAIO)
        m = min(m, dist_eixo(G.matrix_world @ G.pose.bones[f"{l}Hand{d}3"].tail, c) - RAIO)
    return m

ULT = {}; LOG = []
def pose(t):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = O + L * hip_lado(t) + U * hip_z(t); setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(-8)))                 # tronco mais colado na escada (pressa)
    rotW("Hips", Quaternion(U, math.radians(4.5 * math.sin(2 * math.pi * t))))
    rotW("Spine1", Quaternion(EIXO, math.radians(-3)))
    rotW("Spine2", Quaternion(U, math.radians(-4 * math.sin(2 * math.pi * t))))
    rotW("Neck", Quaternion(EIXO, math.radians(-12)))                 # olha para cima, para as mãos
    rotW("Head", Quaternion(EIXO, math.radians(-6)))
    info = {}
    # ---- pernas
    for l in ("Left", "Right"):
        u, ks, kc = estado(PE, l, t)
        polo = P(l + "UpLeg") + F * 0.5 + L * (SIDE[l] / abs(SIDE[l])) * 0.75 + U * 0.2   # joelho para a frente e para fora
        if u is None:
            b = bola(l, ks); p = 0.0; a = tornozelo_pitch(b, p)
            for _ in range(60):
                ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
                canela = (P(l + "Foot") - P(l + "Leg")).normalized()
                ang = math.degrees(canela.angle(Quaternion(EIXO, math.radians(-p)) @ F))
                longe = (P(l + "UpLeg") - a).length > 0.985 * LEG
                if (ang - ANG0 <= 18.0 and not longe) or p >= 34: break
                p += 1.0; a = tornozelo_pitch(b, p)          # calcanhar sobe girando na bola (nunca passa de 35°)
            st = "apoio"; ULT[l] = (a.copy(), p)
        else:
            a_ini, p_ini = ULT.get(l, (tornozelo_pitch(bola(l, ks), 10), 10))
            a_fim = tornozelo_pitch(bola(l, kc), 0)
            k0 = a_ini - F * 0.11 + U * 0.04                               # tira a ponta do degrau puxando para trás
            k1 = O + F * (DL - 0.24) + L * SIDE[l] + U * ((ks + 1) * R + H_ANK + 0.05)
            k2 = a_fim - F * 0.09 + U * 0.06                               # chega por cima do degrau, por trás
            a = curva([a_ini, k0, k1, k2, a_fim], ss(u) * 0.15 + u * 0.85)
            p = perfil([p_ini, 8, 0, -4, 0], u)
            st = "voo"
        e = ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
        if st == "voo":
            # pé no ar quase neutro em relação à canela: entre 12° para cima e 25° para baixo
            for _ in range(80):
                canela = (P(l + "Foot") - P(l + "Leg")).normalized()
                tz = math.degrees(canela.angle(Quaternion(EIXO, math.radians(-p)) @ F)) - ANG0
                if tz > 12: p += 1.0
                elif tz < -25: p -= 1.0
                else: break
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if st == "apoio" and p > 0:                                       # dedos acompanham o degrau
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 30))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        canela = (P(l + "Foot") - P(l + "Leg")).normalized()
        tz = math.degrees(canela.angle(Quaternion(EIXO, math.radians(-p)) @ F)) - ANG0
        joelho_f = (P(l + "Leg") - O).dot(F)
        info[l] = (st, round(p), round(tz), round(joelho_f, 3), round(e, 3))
    # ---- braços: pegada por cima do degrau — palma encostada atrás do vergalhão, dedos abertos passando por cima e
    #      fechando pela frente (cada falange dobra só até encostar na barra), polegar por baixo
    for l in ("Right", "Left"):
        u, ks, kc = estado(MAOS, l, t)
        fora = L if l == "Left" else -L
        y_t = (U + fora * 0.12).normalized(); p_t = F.copy()
        Rm = quadro_mao(l, y_t, p_t)
        def punho_de(k): return junta(l, k) - Rm @ OFF[l]
        if u is None:
            alvo = punho_de(ks); fecha = 1.0; kr = ks
        else:
            a0, a1 = punho_de(ks), punho_de(kc)
            k0 = a0 - F * 0.08 + U * 0.03; k1 = (a0 + a1) * 0.5 - F * 0.11; k2 = a1 - F * 0.07 + U * 0.05
            u2 = max(0.0, min(1.0, (u - 0.14) / 0.72))                       # dedos abrem antes de sair e fecham depois de chegar
            alvo = curva([a0, k0, k1, k2, a1], u2); fecha = perfil([1.0, 0.0, 0.0, 0.0, 0.0, 0.0, 1.0], u); kr = ks if u < 0.5 else kc
        alto = max(0.0, min(1.0, (alvo.z - P(l + "Arm").z) / 0.3))
        rotW(l + "Shoulder", Quaternion(F, math.radians((10 if l == "Left" else -10) * alto)))   # clavícula sobe com o braço
        polo = P(l + "Arm") - U * 0.35 + fora * 0.30 - F * 0.25
        e = ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        Mh2 = Wm(l + "Hand"); sc3 = Mh2.to_scale(); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(sc3.to_4d()))
        if u is not None: kr = round((P(l + "Hand").z + 0.07 - O.z) / R)      # no ar: o degrau mais perto da mão
        envolver(l, degrau(kr) + L * MAO[l], fecha)
        info[l + "M"] = (round(e, 3), round(folga_dedos(l, degrau(kr) + L * MAO[l]), 3))
    upd()
    return info

# ---- escada de referência (só para ver no Blender; não vai para o jogo)
for nome in ("escada_mao_ref",):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
bm = bmesh.new()
def cil(p0, p1, r):
    d = p1 - p0; ret = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=r, radius2=r, depth=d.length)
    rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation((p0 + p1) * 0.5) @ rot, verts=ret["verts"])
for s in (-1, 1):
    base = O + F * DL + L * (0.22 * s); cil(base, base + U * 4.0, 0.02)
for k in range(1, 16): c = degrau(k); cil(c - L * 0.22, c + L * 0.22, 0.015)
me = bpy.data.meshes.new("escada_mao_ref"); bm.to_mesh(me); bm.free()
ob = bpy.data.objects.new("escada_mao_ref", me); sc.collection.objects.link(ob)

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
pose(0.999)                                   # passada de aquecimento: guarda onde cada pé estava
for l in ULT: ULT[l] = (ULT[l][0] - U * 2 * R, ULT[l][1])
for i in range(N):
    info = pose(i / (N - 1))
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    LOG.append(f"{i:2d} E {info['Left']} D {info['Right']} maoE {info['LeftM']} maoD {info['RightM']}")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print("\n".join(LOG))
