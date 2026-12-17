# Ação "andar" do gato (ciclo fechado, no lugar). Marcha lateral: TE 0, FE 0.25, TD 0.5, FD 0.75. Pés plantados no apoio.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene
DZF = globals().get("DZF", 0.020); DZT = globals().get("DZT", 0.030)
T = globals().get("T_", 31); S = globals().get("S_", 0.72); BETA = 0.62   # onça (vídeo do Pantanal): ciclo 1,3 s, passada longa
KF = globals().get("KF", 1.9); ERG_F = globals().get("ERG_F", 0.05); ERG_T = globals().get("ERG_T", 0.06); SWF = globals().get("SWF", 16); NAR = globals().get("NAR", 0.85)
A_N = globals().get("A_N", -22); A_H = globals().get("A_H", -42); BOB = globals().get("BOB", 7.0); SWAY = globals().get("SWAY", 6.0); OLHAR = globals().get("OLHAR", 32.0); CHEIRA = globals().get("CHEIRA", 22.0)
RABO_P = globals().get("RABO_P", [-6, -2, 2, 6, 10, 14])
CURSO = S * BETA                 # quanto a pata anda para trás no apoio
U = S / T                        # m/quadro do corpo
RABO_ERGUE = [0, 0, 0, 0, 0, 0]   # onça: rabo caído na curva natural
FRENTE = Vector((0, -1, 0)); X = Vector((1, 0, 0)); Z = Vector((0, 0, 1))
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; COMP = {b.name: b.length for b in arm.data.bones}
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def apontar(nome, cab, alvo, extra=None):
    R0 = REST[nome].to_3x3(); d0 = (R0 @ Vector((0, 1, 0))).normalized(); q = d0.rotation_difference((alvo - cab).normalized())
    M = (q.to_matrix() @ R0).to_4x4(); M.translation = cab; return M
def dois_ossos(a0, alvo, a, b, dobra):
    d = alvo - a0; dist = min(d.length, a + b - 1e-4); dn = d.normalized()
    x = (a * a - b * b + dist * dist) / (2 * dist); h = math.sqrt(max(0, a * a - x * x))
    perp = (dobra - dn * dobra.dot(dn)).normalized(); return a0 + dn * x + perp * h, d.length > a + b
def pe(p, yc, z0, ergue):
    """posição da almofada (base dos dedos), ângulo extra da canela/metacarpo (graus, + = calcanhar sobe) e curva dos dedos"""
    if p < BETA:
        s = p / BETA; y = yc - CURSO / 2 + CURSO * s; z = z0
        calc = globals().get("CALC_FIM", 22) * ss((s - 0.6) / 0.4)             # calcanhar sobe no fim do apoio
        return Vector((0, y, z)), calc, 0.0
    s = (p - BETA) / (1 - BETA)
    y0, y1 = yc + CURSO / 2, yc - CURSO / 2; m = (CURSO / BETA) * (1 - BETA) * globals().get("MFAC", 1.0)   # MFAC < 1: menos esticão antes de pisar
    h00, h10, h01, h11 = 2*s**3 - 3*s**2 + 1, s**3 - 2*s**2 + s, -2*s**3 + 3*s**2, s**3 - s**2
    y = h00 * y0 + h10 * m + h01 * y1 + h11 * m; z = z0 + ergue * math.sin(math.pi * s) ** 2
    calc = 22 * (1 - ss(s / 0.35)) + 35 * math.sin(math.pi * s) ** 2   # pata dobra no ar
    return Vector((0, y, z)), calc, 40 * math.sin(math.pi * s) ** 2
ac = bpy.data.actions.get("on_andar")
if ac: bpy.data.actions.remove(ac)
ac = bpy.data.actions.new("on_andar"); arm.animation_data_create(); arm.animation_data.action = ac
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
bpy.context.view_layer.update()
H = lambda n: REST[n].translation.copy()
FASE = {"TE": 0.0, "FE": 0.25, "TD": 0.5, "FD": 0.75}
log = []; esticou = []; ajuste_f = {}
DROPF = globals().get("DROPF") or [0.0] * T; DROPT = globals().get("DROPT") or [0.0] * T; NEED_F = [0.0] * T; NEED_T = [0.0] * T
def queda(junta, alvo, L):
    v = alvo - junta; hh = v.x * v.x + v.y * v.y
    if v.length <= L or hh >= L * L: return 0.0 if v.length <= L else 0.05
    return max(0.0, -math.sqrt(L * L - hh) - v.z)
REP = globals().get('REP', 4)
for f in range(REP * T + 1):
    fase = (f % T) / T; G = f / (REP * T)
    for pb in arm.pose.bones: pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)   # cada quadro parte do repouso
    bpy.context.view_layer.update()
    dzF = -DZF - DROPF[f % T]; dzT = -DZT - DROPT[f % T]
    dz = dzF; Psh = H("escapula.E").copy(); Psh.x = 0; ang = -math.asin(max(-0.5, min(0.5, (dzF - dzT) / max(0.3, H("coxa.E").y - Psh.y))))
    gui = math.radians(2.5 * math.sin(2 * math.pi * fase))           # ondulação lateral
    Mp = Matrix.Translation(Vector((0, 0, dz))) @ Matrix.Translation(Psh) @ Quaternion(X, ang).to_matrix().to_4x4() @ Matrix.Translation(-Psh) @ Matrix.Translation(H("pelve")) @ Quaternion(Z, gui).to_matrix().to_4x4() @ Matrix.Translation(-H("pelve")) @ REST["pelve"]
    arm.pose.bones["pelve"].matrix = Mp; bpy.context.view_layer.update()
    # tórax gira ao contrário da pelve (coluna em S)
    Tt = arm.pose.bones["torax"].matrix @ REST["torax"].inverted(); cT = (Tt @ H("torax").to_4d()).to_3d()
    arm.pose.bones["torax"].matrix = Matrix.Translation(cT) @ Quaternion(Z, -2 * gui).to_matrix().to_4x4() @ Matrix.Translation(-cT) @ arm.pose.bones["torax"].matrix
    bpy.context.view_layer.update()
    for lado in "ED":
        # ---- dianteira
        p = (fase + FASE["F" + lado]) % 1
        ycF = REST[f"dedosf.{lado}"].translation.y - 0.007 + globals().get("RECUO_F", 0.03)
        bola, calc, dedo = pe(p, ycF, globals().get("Z0F", 0.040), ERG_F); calc = calc * KF if p >= BETA else calc; bola.x = REST[f"dedosf.{lado}"].translation.x * NAR + 0.0095 * (1 - NAR)
        esc = arm.pose.bones[f"escapula.{lado}"]
        sw = math.radians(SWF) * max(-1.2, min(1.2, (bola.y - ycF) / (CURSO / 2)))   # escápula acompanha a pata (+ = ombro para trás)
        Mt = arm.pose.bones["torax"].matrix @ REST["torax"].inverted()
        Me = Mt @ REST[f"escapula.{lado}"]; topo = Me.translation.copy()
        esc.matrix = Matrix.Translation(topo) @ Quaternion(X, sw).to_matrix().to_4x4() @ Matrix.Translation(-topo) @ Me; bpy.context.view_layer.update()
        ombro = esc.tail.copy()
        dmc0 = (REST[f"mao.{lado}"].to_3x3() @ Vector((0, 1, 0))).normalized()          # metacarpo: punho -> almofada
        alc = COMP[f"braco.{lado}"] + COMP[f"antebraco.{lado}"] - 0.002
        wal = max(1 - ss(p / (BETA * 0.5)), ss((p - BETA * 0.5) / (BETA * 0.5))) if p < BETA else ss(((p - BETA) / (1 - BETA) - 0.55) / 0.45)   # pontas do apoio e fim do balanço: punho alinhado com a perna
        if p >= BETA: calc = calc * (1 - wal)
        if p < BETA: calc = 0.0
        dlin = (bola - ombro).normalized(); dbase = dmc0.slerp(dlin, wal) if hasattr(dmc0, "slerp") else (dmc0 * (1 - wal) + dlin * wal).normalized()
        punho0 = bola - (Quaternion(X, math.radians(-calc)) @ dbase) * COMP[f"mao.{lado}"]
        if p < BETA or p > 0.88: NEED_F[f % T] = max(NEED_F[f % T], queda(ombro, punho0, (COMP[f"braco.{lado}"] + COMP[f"antebraco.{lado}"]) * 0.975))
        for k in range(12):   # sem alcance: o punho desce (metacarpo mais em pé), 3° por vez
            dmc = Quaternion(X, math.radians(-calc + 3 * k)) @ dbase; punho = bola - dmc * COMP[f"mao.{lado}"]
            if (punho - ombro).length <= alc: break
        ajuste_f[(f, lado)] = 3 * k
        if BETA <= p <= 0.88:   # no ar: a pata não estica a perna até o limite (vem mais perto do corpo)
            Lm = (COMP[f"braco.{lado}"] + COMP[f"antebraco.{lado}"]) * 0.96; dv = punho - ombro
            if dv.length > Lm: sh = dv.normalized() * (dv.length - Lm); punho = punho - sh; bola = bola - sh
        cot, est = dois_ossos(ombro, punho, COMP[f"braco.{lado}"], COMP[f"antebraco.{lado}"], Vector((0, 1, 0)))
        if est: esticou.append((f, "F" + lado))
        for nm, a, b in ((f"braco.{lado}", ombro, cot), (f"antebraco.{lado}", cot, punho), (f"mao.{lado}", punho, bola)):
            arm.pose.bones[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        if f"axila.{lado}" in arm.pose.bones:   # osso auxiliar: metade da rotação do braço
            qb = arm.pose.bones[f"braco.{lado}"].rotation_quaternion.copy(); arm.pose.bones[f"axila.{lado}"].rotation_mode = 'QUATERNION'
            arm.pose.bones[f"axila.{lado}"].rotation_quaternion = Quaternion((1, 0, 0, 0)).slerp(qb, globals().get("AX_MIX", 0.5)); bpy.context.view_layer.update()
        dd = Quaternion(X, math.radians(-dedo)) @ (REST[f"dedosf.{lado}"].to_3x3() @ Vector((0, 1, 0)))
        arm.pose.bones[f"dedosf.{lado}"].matrix = apontar(f"dedosf.{lado}", bola, bola + dd); bpy.context.view_layer.update()
        # ---- traseira
        p = (fase + FASE["T" + lado]) % 1
        ycT = REST[f"dedost.{lado}"].translation.y - 0.010 - globals().get("AVANCO_T", 0.0)
        bola, calc, dedo = pe(p, ycT, globals().get("Z0T", 0.040), ERG_T); bola.x = REST[f"dedost.{lado}"].translation.x * NAR + 0.0095 * (1 - NAR)
        if p < BETA: bola.z += globals().get("SOBE_PAD", 0.00028) * calc   # calcanhar sobe: a almofada não afunda
        quad = (arm.pose.bones["pelve"].matrix @ REST["pelve"].inverted() @ H(f"coxa.{lado}").to_4d()).to_3d()
        dmt = (REST[f"canela.{lado}"].to_3x3() @ Vector((0, 1, 0))).normalized()
        dmt = Quaternion(X, math.radians(calc if p < BETA else -calc)) @ dmt   # apoio: calcanhar sobe para a frente, por cima dos dedos
        jar = bola - dmt * COMP[f"canela.{lado}"]
        if p < BETA or p > 0.88: NEED_T[f % T] = max(NEED_T[f % T], queda(quad, jar, (COMP[f"coxa.{lado}"] + COMP[f"perna.{lado}"]) * 0.96))
        if BETA <= p <= 0.88:
            Lm = (COMP[f"coxa.{lado}"] + COMP[f"perna.{lado}"]) * 0.95; dv = jar - quad
            if dv.length > Lm: sh = dv.normalized() * (dv.length - Lm); jar = jar - sh; bola = bola - sh
        joe, est = dois_ossos(quad, jar, COMP[f"coxa.{lado}"], COMP[f"perna.{lado}"], FRENTE)
        if est: esticou.append((f, "T" + lado))
        for nm, a, b in ((f"coxa.{lado}", quad, joe), (f"perna.{lado}", joe, jar), (f"canela.{lado}", jar, bola)):
            arm.pose.bones[nm].matrix = apontar(nm, a, b); bpy.context.view_layer.update()
        dd = Quaternion(X, math.radians(-dedo)) @ (REST[f"dedost.{lado}"].to_3x3() @ Vector((0, 1, 0)))
        arm.pose.bones[f"dedost.{lado}"].matrix = apontar(f"dedost.{lado}", bola, bola + dd); bpy.context.view_layer.update()
    # cabeça baixa (vídeo): pescoço inclinado para baixo, focinho para baixo/frente; afunda um pouco a cada pisada da frente
    bob = BOB * math.cos(4 * math.pi * (fase + 0.25))          # aceno a cada pisada da frente
    sway = SWAY * math.sin(2 * math.pi * (fase + 0.25))       # pescoço balança com os ombros
    def jan(a, b, c, d): return ss((G - a) / (b - a)) * (1 - ss((G - c) / (d - c)))
    olhar = OLHAR * jan(0.18, 0.28, 0.40, 0.50) - OLHAR * 0.7 * jan(0.52, 0.60, 0.66, 0.74)   # vira para olhar um lado, depois o outro
    cheira = CHEIRA * jan(0.78, 0.86, 0.92, 0.99)                                            # baixa para cheirar o chão
    dirA = lambda a: Vector((0, -math.cos(math.radians(a)), math.sin(math.radians(a))))
    def dirAY(a, yaw): return Quaternion(Z, math.radians(yaw)) @ dirA(a)
    pc = arm.pose.bones["pescoco"]; h0 = pc.head.copy(); pc.matrix = apontar("pescoco", h0, h0 + dirAY(A_N - bob * 0.6 - cheira * 0.6, sway + olhar * 0.45)); bpy.context.view_layer.update()
    hc = arm.pose.bones["cabeca"]; h1 = hc.head.copy(); hc.matrix = apontar("cabeca", h1, h1 + dirAY(A_H - bob - cheira, sway * 0.6 + olhar)); bpy.context.view_layer.update()
    # rosto vivo (vídeos): orelhas giram atentas, uma de cada vez, e balançam com o passo; olhos varrem o caminho
    if "orelha.E" in arm.pose.bones:
        for ln, s_, ph in (("E", 1, 0.0), ("D", -1, 0.37)):
            o = arm.pose.bones[f"orelha.{ln}"]; o.rotation_mode = 'XYZ'
            gira = 18 * math.sin(2 * math.pi * (fase + ph)) ** 3                    # vira para o lado/para trás e volta
            o.rotation_euler = (math.radians(4 * math.sin(4 * math.pi * fase + ph * 6)), math.radians(s_ * gira), 0)
            olho = arm.pose.bones[f"olho.{ln}"]; olho.rotation_mode = 'XYZ'
            olho.rotation_euler = (math.radians(-3 + 2 * math.sin(2 * math.pi * fase)), 0, math.radians(8 * math.sin(2 * math.pi * fase + 1.2)))
        bpy.context.view_layer.update()
    for i in range(1, 7):
        arm.pose.bones[f"rabo{i}"].rotation_quaternion = Quaternion(Z, math.radians(4 * math.sin(2 * math.pi * fase - 0.6 * i))) @ Quaternion(X, math.radians(RABO_P[i - 1] + 2 * math.sin(4 * math.pi * fase - 0.6 * i)))   # rabo pendurado, ponta curvada para cima
    bpy.context.view_layer.update()
    for pb in arm.pose.bones: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = REP * T - 1; ac.use_cyclic = True
sc.frame_start = 0; sc.frame_end = REP * T - 1; sc.render.fps = 24
print(f"ciclo {T} q, passada {S} m, curso no apoio {CURSO:.3f} m, velocidade {U * 24:.3f} m/s")
print("ajuste do punho (graus) por quadro:", {k: v for k, v in ajuste_f.items() if v})
print("pernas que não alcançaram:", sorted(set(esticou)) or "nenhuma")
print("NEED_F", [round(x * 1000) for x in NEED_F]); print("NEED_T", [round(x * 1000) for x in NEED_T])
bpy.ops.wm.save_mainfile()
