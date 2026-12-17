# Afundar a partir da superfície (06/10/2026) — natação, etapa 4 (depois de mergulho_cabeca_APROVADA).
# "Mergulho de canivete" (duck dive): nadando na superfície -> dobra o quadril (cabeça e tronco descem, pernas ficam na
# superfície) -> levanta as pernas retas para fora d'água (o peso delas fora d'água empurra o corpo para baixo) -> braçada
# de peito puxando até as coxas + pernada de rã (empurram para baixo) -> nivela no fundo -> 1 braçada de peito submersa
# (a mesma do mergulho_cabeca_APROVADA) -> termina em flecha.
# Começa EXATAMENTE no quadro 0 do nadar_APROVADA (mistura osso a osso nos primeiros 0,3 s) e usa a mesma linha d'água.
# Física por quadro: empuxo pela fração do corpo fora d'água (equilíbrio = pose do nado), arrasto quadrático, empuxo das
# braçadas/pernadas ao longo do eixo do corpo. Grava SÓ a ação "afundar" (nova).
import bpy, math, bmesh
from mathutils import Vector, Matrix, Quaternion
BASE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\natacao\base_genies.py"
src = open(BASE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, BASE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]; ss = g["ss"]
O, F, L, U, EIXO, RF = g["O"], g["F"], g["L"], g["U"], g["EIXO"], g["RF"]
sc = bpy.context.scene
NOME = "afundar"; FPS = 30; T_FIM = 3.3; N = int(T_FIM * FPS) + 1
GRAV = 9.81; KD = 0.8; KD_LADO = 1.6          # arrasto ao longo do corpo (flecha) e de través
MESH = bpy.data.objects["Default"]

# ---------------------------------------------------------------- repouso, linha d'água do nado, quadro 0 do nado
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
HIP_REP = P("Hips").z
AGUA = HIP_REP + 0.10                                     # mesma linha d'água do nadar_APROVADA
LEGA = (P("LeftLeg") - P("LeftUpLeg")).length + (P("LeftFoot") - P("LeftLeg")).length
G.animation_data.action = bpy.data.actions["nadar_APROVADA"]; sc.frame_set(0); upd()
NADO0 = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in G.pose.bones if not pb.name.endswith("Bind")}
HIP_N0 = P("Hips")
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
def fora(l): return L if l == "Left" else -L
def sg(l): return 1.0 if l == "Left" else -1.0

def spline(knots, t):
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
def spline_v(knots, u):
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
def em_corpo(c, A, B, f): return A * c[0] + B * c[1] + f * c[2]
def frame_corpo(phi):
    q = Quaternion(EIXO, math.radians(-phi)); return q @ U, q @ F

# ---------------------------------------------------------------- braçada/pernada de peito (mesmas chaves do mergulho_cabeca_APROVADA)
MAO_K = [(0.00, (0.40, 0.04, 0.065)), (0.14, (0.33, 0.07, 0.24)), (0.30, (0.16, 0.22, 0.21)), (0.42, (-0.08, 0.25, 0.08)),
         (0.55, (-0.37, 0.08, 0.11)), (0.68, (-0.38, 0.06, 0.10)), (0.78, (-0.18, 0.21, 0.06)), (0.88, (0.12, 0.21, 0.04)),
         (1.00, (0.40, 0.04, 0.065))]
POLO_K = [(0.00, (-0.05, -0.18, 0.40)), (0.14, (0.00, -0.20, 0.42)), (0.30, (0.05, -0.15, 0.42)), (0.42, (-0.05, -0.10, 0.35)),
          (0.55, (-0.10, -0.10, 0.30)), (0.68, (-0.10, -0.10, 0.30)), (0.78, (-0.25, 0.10, 0.20)), (0.88, (-0.20, 0.10, 0.25)),
          (1.00, (-0.05, -0.18, 0.40))]
PALMA_K = [(0.00, (0.0, 1.0, 0.0)), (0.14, (-0.2, 0.5, 0.85)), (0.30, (-0.85, 0.4, 0.3)), (0.42, (-0.9, 0.2, -0.3)),
           (0.55, (-0.4, -0.3, -0.85)), (0.68, (-0.2, -0.3, -0.9)), (0.78, (0.0, -1.0, -0.2)), (0.88, (0.1, -0.3, -0.95)),
           (1.00, (0.0, 1.0, 0.0))]
PERNA_K = [(0.00, (-LEGA * 0.985, 0.0, -0.010)), (0.68, (-LEGA * 0.985, 0.0, -0.010)), (0.80, (-0.32, -0.13, 0.09)),
           (0.89, (-0.52, -0.03, 0.24)), (1.00, (-LEGA * 0.985, 0.0, -0.010))]
PF_K = [(0.00, (30.0,)), (0.68, (30.0,)), (0.78, (-15.0,)), (0.90, (-12.0,)), (1.00, (30.0,))]
def empuxo_nado(u):
    a = 0.0
    if 0.14 <= u <= 0.56: a += 4.2 * math.sin(math.pi * (u - 0.14) / 0.42)
    if 0.86 <= u <= 1.00: a += 3.6 * math.sin(math.pi * (u - 0.86) / 0.14)
    return a
def arrasto_extra(u):
    return 1.0 + (1.6 * math.sin(math.pi * (u - 0.70) / 0.20) if 0.70 <= u <= 0.90 else 0.0)

# ---------------------------------------------------------------- roteiro (s)
# tronco: 72° = pose do nado; 180° = de cabeça para baixo, vertical; 90° = deitado
PHI = globals().get("PHI", [(0.0, 72.0), (0.12, 74.0), (0.40, 138.0), (0.62, 170.0), (0.78, 175.0), (0.95, 162.0), (1.22, 122.0),
       (1.50, 98.0), (1.8, 91.0), (3.3, 88.0)])
# direção das pernas (quadril -> pés), medida igual ao tronco: 90° = para trás na horizontal; 180° = para cima
LAM = [(0.0, 90.0), (0.25, 90.0), (0.50, 96.0), (0.70, 128.0), (0.86, 168.0), (0.96, 170.0)]
T_RETA = 0.96                                             # daqui em diante as pernas seguem a linha do corpo
CAB = [(0.0, 0.0), (0.30, 16.0), (0.62, 22.0), (1.2, 10.0), (1.8, 0.0), (2.2, -4.0), (3.3, -4.0)]
ARCO = [(0.0, 0.0), (0.6, -6.0), (1.2, 0.0), (1.8, 8.0), (2.3, 2.0), (3.3, 2.0)]
T_BL = 0.30                                               # mistura com o quadro 0 do nado
# fase da braçada u (0..1) no tempo: puxada para descer, recuperação com pernada, deslize, 1 ciclo completo nivelado
def fase(t):
    if t < 0.40: return None
    if t < 0.95: return 0.55 * (t - 0.40) / 0.55
    if t < 1.15: return 0.55 + 0.13 * (t - 0.95) / 0.20
    if t < 1.55: return 0.68 + 0.32 * (t - 1.15) / 0.40
    if t < 2.05: return None
    if t < 3.25: return (t - 2.05) / 1.20
    return None

# ---------------------------------------------------------------- pose
def por_pe(l, p):
    Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
    Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
def pf_bruto(l):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = (P(l + "ToeBase") - P(l + "Foot")); pe = pe - EIXO * pe.dot(EIXO); pe.normalize()
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe)))
PF0 = pf_bruto("Left"); por_pe("Left", 20.0); SINAL = 1.0 if pf_bruto("Left") - PF0 > 0 else -1.0
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
def pf(l): return SINAL * (pf_bruto(l) - PF0)
def pe_com_pf(l, alvo):
    por_pe(l, 0.0); base = pf(l); por_pe(l, alvo - base)
ANTES = {}
def pose(fr, hip):
    t = fr / FPS
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    phi = spline(PHI, t); A, B = frame_corpo(phi)
    Mh = Wm("Hips"); Mh.translation = hip; setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(-phi)))
    arco = spline(ARCO, t)
    rotW("Spine1", Quaternion(EIXO, math.radians(arco * 0.5))); rotW("Spine2", Quaternion(EIXO, math.radians(arco * 0.5)))
    cab = spline(CAB, t)
    rotW("Neck", Quaternion(EIXO, math.radians(-cab * 0.5))); rotW("Head", Quaternion(EIXO, math.radians(-cab * 0.5)))
    u = fase(t); info = {}
    # ---- pernas: retas e juntas na direção LAM (canivete); depois na linha do corpo; pernada de rã nas fases de recuperação
    lam = spline(LAM, t) if t < T_RETA else phi
    D = -U * math.cos(math.radians(lam)) - F * math.sin(math.radians(lam))
    for l in ("Left", "Right"):
        rel = D * (LEGA * 0.985) - fora(l) * 0.010; polo = P(l + "UpLeg") + B * 0.5; alvo_pf = 30.0
        if u is not None and u > 0.68:
            rel = em_corpo(spline_v(PERNA_K, u), A, B, fora(l)); polo = P(l + "UpLeg") + B * 0.5 + fora(l) * 0.35
            alvo_pf = max(-18.0, min(32.0, spline_v(PF_K, u)[0]))
        ik2(l + "UpLeg", l + "Leg", l + "Foot", P(l + "UpLeg") + rel, polo)
        pe_com_pf(l, alvo_pf)
        info[l] = round(pf(l), 1)
    # ---- braços: flecha à frente (para o fundo) -> braçada de peito
    for l in ("Left", "Right"):
        f = fora(l)
        def alvo_de(S):
            if u is None: return S + em_corpo(MAO_K[0][1], A, B, f)
            return S + em_corpo(spline_v(MAO_K, u), A, B, f)
        S = P(l + "Arm"); alvo = alvo_de(S)
        alto = max(0.0, min(1.0, (alvo - S).dot(A) / 0.35))
        rotW(l + "Shoulder", Quaternion(B, math.radians(sg(l) * 22 * alto)))
        S = P(l + "Arm"); alvo = alvo_de(S)
        for bn in (l + "Arm", l + "ForeArm", l + "Hand"):
            if bn in ANTES: G.pose.bones[bn].matrix_basis = ANTES[bn]
        upd()
        polo = S + em_corpo(spline_v(POLO_K, u if u is not None else 0.0), A, B, f)
        e = ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        alvo_n = em_corpo(spline_v(PALMA_K, u if u is not None else 0.0), A, B, f).normalized()
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        pal = Wm(l + "Hand").to_3x3() @ Vector((0, 0, 1))
        pal_p = (pal - ante * pal.dot(ante)); alvo_p = (alvo_n - ante * alvo_n.dot(ante))
        if pal_p.length > 0.05 and alvo_p.length > 0.05: rotW(l + "Hand", pal_p.normalized().rotation_difference(alvo_p.normalized()))
        info[l + "M"] = round(e, 3)
    upd()
    for l in ("Left", "Right"):
        for bn in (l + "Arm", l + "ForeArm", l + "Hand"): ANTES[bn] = G.pose.bones[bn].matrix_basis.copy()
    # ---- mistura com o quadro 0 do nado (continuidade com o nadar_APROVADA)
    if t < T_BL:
        w = ss(t / T_BL)
        for pb in G.pose.bones:
            if pb.name not in NADO0: continue
            l0, q0 = NADO0[pb.name]
            pb.location = l0.lerp(pb.location.copy(), w); pb.rotation_quaternion = q0.slerp(pb.rotation_quaternion.copy(), w)
        upd()
    return info, A

# fração do corpo fora d'água (massas por segmento, pelos pontos do esqueleto)
SEG = [("Head", 0.08), ("Neck", 0.02), ("Spine2", 0.16), ("Spine", 0.13), ("Hips", 0.12)] + \
      [(l + b, m) for l in ("Left", "Right") for b, m in (("UpLeg", 0.05), ("Leg", 0.055), ("Foot", 0.035), ("ToeBase", 0.01),
                                                           ("Arm", 0.015), ("ForeArm", 0.015), ("Hand", 0.012))]
MT = sum(m for _, m in SEG)
def fora_dagua():
    fo = 0.0
    for b, m in SEG:
        z = P(b).z; fo += m * max(0.0, min(1.0, (z - AGUA + 0.04) / 0.08))
    return fo / MT

# ---------------------------------------------------------------- grava (física quadro a quadro)
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
OSSOS = ["Hips", "Spine1", "Spine2", "Neck", "Head"] + [l + b for l in ("Left", "Right") for b in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")]
hip = HIP_N0.copy(); vel = F * 1.0                         # velocidade do nado
FEQ = None; LOG = []; ROT = []; TZS = []; PROF = 0.0
SUB = 10; dt = 1.0 / (FPS * SUB); F_BOIA = 0.04
for fr in range(N):
    info, A = pose(fr, hip)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    fo = fora_dagua()
    if FEQ is None: FEQ = fo                                 # (só informativo: fração fora d'água na pose do nado)
    TZS += [info["Left"], info["Right"]]; ROT.append({b: Wm(b).to_quaternion() for b in OSSOS})
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh()
    zmin = min((MESH.matrix_world @ v.co).z for v in me.vertices); MESH.evaluated_get(dg).to_mesh_clear(); PROF = max(PROF, AGUA - zmin)
    t = fr / FPS; u = fase(t)
    LOG.append(f"{fr:3d} quadril f {(hip - O).dot(F):+.2f} z {hip.z - AGUA:+.2f}  fora d'água {fo * 100:4.0f}%  phi {spline(PHI, t):5.1f}  v {vel.length:.2f}")
    ax = A if A.dot(F) >= -0.2 else A                         # empuxo das braçadas: para o lado da cabeça
    for _ in range(SUB):
        acc = U * (GRAV * (F_BOIA - fo) / (1.0 - F_BOIA))   # empuxo x peso: boia com ~4% fora d'água (pulmão cheio)
        if t < T_BL: acc = Vector()                           # ainda nadando: o nado sustenta o corpo na superfície
        if acc.z > 0: acc *= max(0.15, 1.0 - max(0.0, AGUA - hip.z) / 0.6)   # pulmão comprime com a profundidade
        s = vel.length
        if s > 1e-6:
            al = abs(vel.normalized().dot(A)); k = KD * al + KD_LADO * (1 - al)
            if u is not None: k *= arrasto_extra(u)
            acc -= vel * (k * s)
        if u is not None: acc += ax * empuxo_nado(u) * (globals().get("K_PUXA1", 0.30) if t < 1.6 else 1.0)   # 1ª puxada: só ajuda a descer
        vel = vel + acc * dt
        if fo < 0.02 and t > 0.9:                             # todo submerso: a trajetória segue o eixo do corpo
            d = A if A.dot(F) > 0 else vel.normalized()
            vel = vel.length * vel.normalized().slerp(d, min(1.0, dt / 0.15))
        hip = hip + vel * dt
pico = []
for b in OSSOS:
    w = []
    for i in range(N - 1):
        d = ROT[i + 1][b] @ ROT[i][b].inverted(); ax_, an = d.to_axis_angle(); an = an if an <= math.pi else an - 2 * math.pi
        w.append(ax_ * math.degrees(an))
    ac = [((w[i + 1] - w[i]).length, i + 1) for i in range(len(w) - 1)]
    pico.append((round(max(ac)[0], 1), max(ac)[1], b))
pico.sort(reverse=True)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = FPS

# ---------------------------------------------------------------- referências (só Blender)
def caixa(nome, c0, c1, cor):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((c0[i] + (v.co[i] + 0.5) * (c1[i] - c0[i]) for i in range(3)))
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); sc.collection.objects.link(o)
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.diffuse_color = cor; me.materials.append(m)
    return o
a0 = O - F * 1.5 - L * 1.5; a1 = O + F * 4.5 + L * 1.5
caixa("Agua_mergulho_ref", (min(a0.x, a1.x), min(a0.y, a1.y), AGUA - 0.002), (max(a0.x, a1.x), max(a0.y, a1.y), AGUA), (0.15, 0.45, 0.65, 0.35))
caixa("Fundo_ref", (min(a0.x, a1.x), min(a0.y, a1.y), AGUA - 1.47), (max(a0.x, a1.x), max(a0.y, a1.y), AGUA - 1.45), (0.36, 0.45, 0.33, 1))
for n in ("Margem_ref", "Agua_ref"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True); o.hide_render = True

print(NOME, N, "quadros; equilíbrio na superfície: %.0f%% do corpo fora d'água; mais fundo (malha): %.2f m" % (FEQ * 100, PROF))
print("tornozelo real (+ = ponta para baixo) min %.1f max %.1f (LEI -20..+35)" % (min(TZS), max(TZS)))
print("tremor:", pico[:6])
print("\n".join(LOG[::4]))
