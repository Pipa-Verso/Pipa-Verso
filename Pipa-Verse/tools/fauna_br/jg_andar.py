# Andar do jaguar (rig AdvancedSkeleton) pelo vídeo do Pantanal: marcha lateral, passada longa, cabeça baixa que acena a cada
# pisada, escápula rolando, coluna ondulando, rabo pendurado balançando; 4 passos (olha um lado, o outro, cheira).
# Tudo calculado no mundo a partir da pose neutra (jg_parado_a_APROVADA q0). Patas plantadas no apoio (IK de 2 ossos).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
MW = arm.matrix_world; MWi = MW.inverted(); X = Vector((1, 0, 0)); Y = Vector((0, 1, 0)); Z = Vector((0, 0, 1))
P = arm.pose.bones
def prof(b): return 0 if b.parent is None else 1 + prof(b.parent)
ORD = sorted(P, key=lambda pb: prof(pb.bone))
arm.animation_data.action = bpy.data.actions["jg_parado_a_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update()
NEUTRO = {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy(), pb.scale.copy()) for pb in P}
W0 = {pb.name: (MW @ pb.matrix).copy() for pb in P}          # pose neutra no mundo
H0 = lambda n: W0[n].translation.copy()
T = globals().get("T_", 31); S = globals().get("S_", 0.56); BETA = globals().get("BETA", 0.62); REP = globals().get("REP", 4)
ERG_F = globals().get("ERG_F", 0.05); ERG_T = globals().get("ERG_T", 0.06); SWF = globals().get("SWF", 14)
BOB = globals().get("BOB", 6.0); SWAY = globals().get("SWAY", 5.0); OLHAR = globals().get("OLHAR", 30.0); CHEIRA = globals().get("CHEIRA", 20.0)
CAB_BAIXA = globals().get("CAB_BAIXA", 14.0)    # graus que a cabeça/pescoço abaixam em relação ao parado (vídeo: cabeça na linha das costas)
CURSO = S * BETA
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-5); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h, d.length > a + b
def mundo(n): return MW @ P[n].matrix
def por(n, Mw): P[n].matrix = MWi @ Mw; bpy.context.view_layer.update()
def girar_mundo(n, q, piv=None):
    Mw = mundo(n); h = Mw.translation.copy() if piv is None else piv
    por(n, Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mw)
def apontar(n, alvo_dir, prox=None):
    """gira o osso n (cabeça fixa) para que o vetor cabeça→ponto 'prox' (ou o próprio eixo do osso) aponte para alvo_dir."""
    Mw = mundo(n); h = Mw.translation.copy()
    ref = ((MW @ P[prox].head) - h) if prox else (Mw.to_3x3() @ Y)
    girar_mundo(n, ref.normalized().rotation_difference(alvo_dir.normalized()), h)
# pernas: raiz, meio, ponta (cabeças dos ossos) e pata
PERNA = {"FL": ("Shoulder_L_0144", "Elbow_L_0145", "Wrist_L_0146", "Fingers1_L_0147"), "FR": ("Shoulder_R_0112", "Elbow_R_0113", "Wrist_R_0114", "Fingers1_R_0115"),
         "TL": ("Hip_L_0220", "Knee_L_0221", "Ankle_L_0222", "Toes1_L_0223"), "TR": ("Hip_R_0186", "Knee_R_0187", "Ankle_R_0188", "Toes1_R_00")}
LEN = {k: ((H0(b) - H0(a)).length, (H0(c) - H0(b)).length, (H0(d) - H0(c)).length) for k, (a, b, c, d) in PERNA.items()}
FASE = {"TL": 0.0, "FL": 0.25, "TR": 0.5, "FR": 0.75}
def caminho(p, base, ergue):
    """posição da pata (base = ponto de apoio neutro) e ângulo do 'calcanhar' (graus): apoio recua CURSO; balanço em arco."""
    if p < BETA:
        s = p / BETA; y = base.y - CURSO / 2 + CURSO * s
        return Vector((base.x, y, base.z)), 30 * ss((s - 0.65) / 0.35)
    s = (p - BETA) / (1 - BETA); y0, y1 = base.y + CURSO / 2, base.y - CURSO / 2; m = (CURSO / BETA) * (1 - BETA)
    h00, h10, h01, h11 = 2*s**3 - 3*s**2 + 1, s**3 - 2*s**2 + s, -2*s**3 + 3*s**2, s**3 - s**2
    y = h00 * y0 + h10 * m + h01 * y1 + h11 * m
    return Vector((base.x, y, base.z + ergue * math.sin(math.pi * s) ** 2)), 30 * (1 - ss(s / 0.3)) + 40 * math.sin(math.pi * s) ** 2
DROP = globals().get("DROP_", None) or [0.0] * T
NEED = [0.0] * T; FALHA = {}
ac = bpy.data.actions.get("jg_andar")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("jg_andar"); arm.animation_data.action = ac
for f in range(REP * T + 1):
    fase = (f % T) / T; G = f / (REP * T)
    for pb in P: q, l, s_ = NEUTRO[pb.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = l; pb.scale = s_
    bpy.context.view_layer.update()
    # ---- corpo: desce (alcance) + balanço de 2 tempos; pelve e tórax ondulam em sentidos opostos
    dz = -DROP[f % T] - 0.006 * math.cos(4 * math.pi * fase)
    gui = math.radians(2.2 * math.sin(2 * math.pi * fase)); rol = math.radians(1.5 * math.sin(2 * math.pi * fase))
    raiz = H0("Root_M_05")
    por("Root_M_05", Matrix.Translation(Vector((0, 0, dz))) @ Matrix.Translation(raiz) @ (Quaternion(Z, gui) @ Quaternion(Y, rol)).to_matrix().to_4x4() @ Matrix.Translation(-raiz) @ mundo("Root_M_05"))
    girar_mundo("Chest_M_09", Quaternion(Z, -2.2 * gui) @ Quaternion(Y, -1.5 * rol))
    # ---- escápulas rolam com a pata (ombro recua quando a pata vai atrás)
    for k, sc_ in (("FL", "Scapula_L_0143"), ("FR", "Scapula_R_0111")):
        p = (fase + FASE[k]) % 1; bola, _ = caminho(p, H0(PERNA[k][3]), ERG_F)
        sw = math.radians(SWF) * max(-1.2, min(1.2, (bola.y - H0(PERNA[k][3]).y) / (CURSO / 2)))
        girar_mundo(sc_, Quaternion(X, sw))
    # ---- pernas
    for k, (a, b, c, d) in PERNA.items():
        frente = k[0] == "F"; p = (fase + FASE[k]) % 1
        base = H0(d) + (Vector((0, 0.03, 0)) if frente else Vector((0, -0.02, 0)))
        bola, calc = caminho(p, base, ERG_F if frente else ERG_T)
        if not frente and p < BETA: bola.z += 0.00025 * calc
        La, Lb, Lc = LEN[k]
        d0 = (H0(c) - H0(d)).normalized()                                     # pata → punho/calcanhar (neutro)
        lado = (X if k[1] == "L" else -X)
        dmet = Quaternion(Vector((1, 0, 0)), math.radians(-calc if frente else calc)) @ d0
        if frente and p >= BETA: dmet = Quaternion(Vector((1, 0, 0)), math.radians(-calc)) @ d0
        ponta_c = bola + dmet * Lc                                               # punho / calcanhar
        r0 = MW @ P[a].head
        if p < BETA or p > 0.88:
            v = ponta_c - r0
            if v.length > (La + Lb) * 0.975: NEED[f % T] = max(NEED[f % T], DROP[f % T] + (v.length - (La + Lb) * 0.975) / max(0.3, -v.z / v.length))
        hint = (H0(b) - (H0(a) + H0(c)) / 2).normalized()
        meio, est = dois_ossos(r0, ponta_c, La, Lb, hint)
        if est and (p < BETA): FALHA.setdefault(k, []).append(f % T)
        apontar(a, meio - r0, b); apontar(b, ponta_c - (MW @ P[b].head), c)
        # pata: no apoio fica com a orientação neutra; calcanhar/punho gira no fim do apoio e no ar
        Wn = W0[c].copy(); Wn.translation = MW @ P[c].head
        por(c, Wn); apontar(c, bola - (MW @ P[c].head), d)
        sw_ = (p - BETA) / (1 - BETA) if p >= BETA else -1
        flex = 0.0 if sw_ < 0 else math.sin(math.pi * sw_)                   # dobra dos dedos no ar
        if f == globals().get('DBG_F', -1): print('DBG', k, 'p %.2f' % p, 'alvo', tuple(round(x,3) for x in bola), 'pata real', tuple(round(x,3) for x in MW @ P[d].head), 'punho alvo', tuple(round(x,3) for x in ponta_c), 'punho real', tuple(round(x,3) for x in MW @ P[c].head), 'meio', tuple(round(x,3) for x in meio), 'meio real', tuple(round(x,3) for x in MW @ P[b].head))
        if flex > 0: girar_mundo(d, Quaternion(lado, math.radians((10 if not frente else -35) * flex)))
        w_flat = 1.0 if sw_ < 0 else max(1 - ss(sw_ / 0.3), ss((sw_ - 0.7) / 0.3))   # deitados no apoio, suave na saída e no pouso
        if w_flat > 0:
            Mc = mundo(d); qf = W0[d].to_quaternion(); qc = Mc.to_quaternion()
            if qc.dot(qf) < 0: qf = -qf
            Mn = Matrix.LocRotScale(Mc.translation, qc.slerp(qf, w_flat), Mc.to_scale()); por(d, Mn)
    # ---- cabeça: baixa, acena a cada pisada da frente, balança com os ombros, olha em volta, cheira
    bob = BOB * math.cos(4 * math.pi * (fase + 0.25)); sway = SWAY * math.sin(2 * math.pi * (fase + 0.25))
    def jan(a_, b_, c_, d_): return ss((G - a_) / (b_ - a_)) * (1 - ss((G - c_) / (d_ - c_)))
    olhar = OLHAR * jan(0.18, 0.28, 0.40, 0.50) - OLHAR * 0.7 * jan(0.52, 0.60, 0.66, 0.74); cheira = CHEIRA * jan(0.78, 0.86, 0.92, 0.99)
    for n, kp, ky in (("Neck_M_010", 0.35, 0.3), ("Neck1_M_011", 0.25, 0.3), ("Head_M_013", 0.4, 0.4)):
        h = MW @ P[n].head
        girar_mundo(n, Quaternion(Z, math.radians((sway + olhar) * ky)) @ Quaternion(X, math.radians((CAB_BAIXA + bob + cheira) * kp)), h)
    # ---- rabo: pendurado, balanço lateral em onda
    for i, n in enumerate(("Tail0_M_0208", "Tail7_M_0209", "Tail8_M_0210", "Tail9_M_0211", "Tail10_M_0212", "Tail11_M_0213", "Tail12_M_0214", "Tail13_M_0215", "Tail14_M_0216", "Tail15_M_0200", "Tail16_M_0218")):
        girar_mundo(n, Quaternion(Z, math.radians(3.0 * math.sin(2 * math.pi * fase - 0.45 * i))))
    for pb in P:
        pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f); pb.keyframe_insert("scale", frame=f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = REP * T - 1; ac.use_cyclic = True
sc.frame_start = 0; sc.frame_end = REP * T - 1
bpy.ops.wm.save_mainfile()
print("falhas de alcance no apoio:", {k: sorted(set(v)) for k, v in FALHA.items()}); print("jg_andar", REP * T, "q | velocidade %.3f m/s" % (S / T * 24), "| NEED (mm)", [round(x * 1000) for x in NEED])
