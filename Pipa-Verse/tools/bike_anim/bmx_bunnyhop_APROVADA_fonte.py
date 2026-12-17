# BUNNY HOP na BMX (13/10/2026, plano "Esportes e rodas", bloco 1). Esqueleto Genies, à mão, sobre a BMX azul aprovada.
# Técnica real do bunny hop: posição de ataque → carga (afunda) → puxa a frente (quadril para trás e para cima, braços esticam,
# roda da frente sobe) → empurra o guidão para a frente e "raspa" os pedais (traseira sai do chão) → voo em parábola de
# gravidade (pernas encolhem, bike nivelada) → as duas rodas chegam juntas → amortece com as pernas → volta ao ataque.
# Reaproveita do pedalar_bmx_sprint_APROVADA (só lendo): medidas da BMX, mão fechada na manopla, pé no pedal com lei do
# tornozelo e contato da sola pela malha. Pedais nivelados, pé direito na frente.
# Grava SÓ as ações novas "bmx_bunnyhop" (corpo) e "bmx_bunnyhop_bike" (objeto BMX_Azul). Não toca nenhuma ação aprovada.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
SPRINT = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\pedalar_bmx_sprint_APROVADA_fonte.py"
_s = open(SPRINT, encoding="utf-8").read()
_base = _s[:_s.index("DEDOS = None; LOG = []")]
_pecas = _s[_s.index("# ---- peças da BMX azul"):_s.index("def pecas_bmx(th, fr):")]
exec(compile(_base, SPRINT, "exec"), globals())
NOME = "bmx_bunnyhop"; N = 42; G_ACEL = 9.81; FPS = 30

# ---------------------------------------------------------------- pedais nivelados, pé direito na frente
_cand = []
for th in (math.pi / 2, -math.pi / 2):
    _cand.append((pedal_b("Right", th).y, th))      # frente = −y
TH0 = min(_cand)[1]

# ---------------------------------------------------------------- roteiro (quadro, valores) — interpolação Catmull-Rom
# quadril NO MUNDO (y para trás, z altura): o corpo do piloto faz um arco só, contínuo (agacha, puxa para trás e para cima,
# passa por cima da bike no voo, amortece); a bike gira e sobe por baixo dele. INC = fração da inclinação do tronco do pedalar em pé
QUAD = [(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.28, 1.12),
        (24, 0.14, 1.15), (29, 0.12, 1.02), (33, 0.11, 0.84), (41, 0.12, 0.88)]
INC = [(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 1.15), (24, 1.0), (29, 0.9), (33, 1.1), (41, 1.0)]
PITCH = [(0, 0.0), (11, 0.0), (15, 20.0), (19, 15.0), (24, 0.0), (28, -2.0), (31, 0.0), (41, 0.0)]   # + = frente para cima
VOO = (16, 31)                                      # traseira no ar (q16 decola, q31 pousa)


def cr(keys, f, i=1):
    """Catmull-Rom nas chaves (quadro, v1, v2...): velocidade contínua (sem tranco nas trocas de fase)."""
    ks = [(k[0], k[i]) for k in keys]
    if f <= ks[0][0]: return ks[0][1]
    if f >= ks[-1][0]: return ks[-1][1]
    for j in range(len(ks) - 1):
        if ks[j][0] <= f <= ks[j + 1][0]: break
    p0 = ks[max(0, j - 1)]; p1 = ks[j]; p2 = ks[j + 1]; p3 = ks[min(len(ks) - 1, j + 2)]
    t = (f - p1[0]) / (p2[0] - p1[0])
    m1 = (p2[1] - p0[1]) / max(1e-6, (p2[0] - p0[0])) * (p2[0] - p1[0])
    m2 = (p3[1] - p1[1]) / max(1e-6, (p3[0] - p1[0])) * (p2[0] - p1[0])
    if p1[1] == p2[1]: m1 = m2 = 0.0                 # patamar: segura parado
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * p1[1] + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2[1] + (t3 - t2) * m2


def altura_traseira(f):
    """Parábola de gravidade real: decola em VOO[0], pousa em VOO[1]."""
    a, b = VOO
    if f <= a or f >= b: return 0.0
    T = (b - a) / FPS; t = (f - a) / FPS
    v0 = G_ACEL * T / 2
    h = v0 * t - G_ACEL * t * t / 2
    # sem tranco: a traseira "descola" ao longo de 3 q (as pernas raspam os pedais) e o pneu amortece 2 q no pouso
    def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
    return h * ss((f - a) / 3.0) * ss((b - f) / 2.0)


# ---------------------------------------------------------------- bike: gira em volta do contato da roda de trás e sobe
# proteção: toda ação hoje ligada à BMX ou às peças ganha usuário falso antes de o trecho do sprint desligar as peças
for _o in [bpy.data.objects["BMX_Azul"]] + list(bpy.data.objects["BMX_Azul"].children):
    if _o.animation_data and _o.animation_data.action: _o.animation_data.action.use_fake_user = True
exec(compile(_pecas, SPRINT, "exec"), globals())     # BR, BR0, PECAS, M0, CR_W (repouso FIXO gravado)
_rb = CR_W[[n for n in CR_W if n.startswith("Back")][0]]
_rf = CR_W[[n for n in CR_W if n.startswith("Front")][0]]
R_RODA = min((M0["Back Wheel"] @ Vector(c)).z for c in PECAS["Back Wheel"].bound_box)
CONTATO_T = Vector((O.x, _rb.y, O.z)); ENTRE_EIXOS = abs(_rf.y - _rb.y)


def B4(f):
    p = math.radians(cr(PITCH, f)); h = altura_traseira(f)
    R = Matrix.Rotation(p, 4, EIXO)                 # sinal conferido no LOG (frente sobe com p > 0)
    return Matrix.Translation(U * h) @ Matrix.Translation(CONTATO_T) @ R @ Matrix.Translation(-CONTATO_T)


def Rb(f): return B4(f).to_3x3()


DEDOS = None; LOG = []; AJ = {}; DIAG = {}; CORR = {}
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
BRACO = {l: (P(l + "ForeArm") - P(l + "Arm")).length + (P(l + "Hand") - P(l + "ForeArm")).length + 0.10 for l in ("Left", "Right")}   # até os nós dos dedos (~10 cm além do punho)
PIOR = {"torn_cima": 0, "torn_baixo": 0, "mao": 0.0, "sola_min": 9.0, "sola_max": -9.0}
CORPO = bpy.data.objects["Default"]
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
VPE = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}


def pedal_w(l, f): return B4(f) @ pedal_b(l, TH0)


def folga_sola(l, f):
    """Sola mais baixa sobre a área do pedal menos o topo do pedal, no referencial da bike (m): + flutua, − entra."""
    Bi = B4(f).inverted(); c = pedal_b(l, TH0); topo = c.z + 0.0115
    dg = bpy.context.evaluated_depsgraph_get(); m = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
    pts = [Bi @ (M @ m.vertices[i].co) for i in VPE[l]]
    zs = [p.z for p in pts if abs(p.x - c.x) < 0.047 and abs(p.y - c.y) < 0.039]
    CORPO.evaluated_get(dg).to_mesh_clear()
    return (min(zs) - topo) if zs else None


def pose(f):
    global DEDOS
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    B = B4(f); R = Rb(f); inc = cr(INC, f)
    hy, hz = cr(QUAD, f, 1), cr(QUAD, f, 2)
    Mh = Wm("Hips"); Mh.translation = O + Vector((0.0, hy, hz)) + CORR.get(f, Vector()); setW("Hips", Mh)   # trajetória no mundo + alcance suavizado
    pit = math.radians(cr(PITCH, f))
    rotW("Hips", Quaternion(EIXO, 0.6 * pit))                                    # o corpo acompanha parte do giro da bike
    rotW("Hips", Quaternion(EIXO, math.radians(-INCL_TRONCO[0] * inc)))
    rotW("Spine1", Quaternion(EIXO, math.radians(-INCL_TRONCO[1] * inc)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-INCL_TRONCO[2] * inc)))
    # alcance real do braço: se o ombro ficou longe da manopla, o corpo inteiro (quadril) vai na direção dela o que faltar
    DIAG["antes"] = P("Hips").copy(); DIAG["falta"] = 0.0; DIAG["vec"] = Vector()
    for _ in range(6):
        falta = 0.0; dirs = Vector()
        for l in ("Left", "Right"):
            ombro = P(l + "Arm"); alvo_m = B @ (O + MANOPLA[l]) - (R @ (-U)) * (R_MANOPLA + 0.024)
            d = alvo_m - ombro; dmax = BRACO[l] * 0.97
            if d.length > dmax: falta = max(falta, d.length - dmax); dirs += d.normalized()
        if falta < 0.002: break
        DIAG["falta"] += falta; DIAG["vec"] += dirs.normalized() * falta
        Mh = Wm("Hips"); Mh.translation = Mh.translation + dirs.normalized() * falta; setW("Hips", Mh)
    olhar = 14 + 0.5 * (sum(INCL_TRONCO) * inc - 30) - math.degrees(0.6 * pit) * 0.7   # cabeça olha à frente, compensa o giro
    rotW("Neck", Quaternion(EIXO, math.radians(olhar)))
    rotW("Head", Quaternion(EIXO, math.radians(12 + 0.5 * (sum(INCL_TRONCO) * inc - 30))))
    info = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        phi = 10.0
        bola = pedal_w(l, f) + R @ (U * (0.025 + AJ.get((f, l), 0.0)))
        for _ in range(60):
            qf = Quaternion(EIXO, math.radians(-phi))
            tornozelo = bola - R @ (qf @ PE0[l])
            e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, P(l + "UpLeg") + R @ (F * 0.6 + fora * (0.16 if l == "Right" else 0.10) + U * 0.25))   # joelho da frente um pouco mais aberto: coxa fora da virilha ao amortecer
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe = (R @ (qf @ PE0[l])).normalized()
            if N0[l] - math.degrees(canela.angle(pe)) >= -18 or phi >= 60: break
            phi += 1.0
        Mf = Wm(l + "Foot"); Rn = (R @ qf.to_matrix() @ RF[l]).to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        c = (P(l + "Foot") - P(l + "Leg")).normalized(); fo = (P(l + "ToeBase") - P(l + "Foot")).normalized()
        info[l] = (round(e, 4), round(N0[l] - math.degrees(c.angle(fo))), round(math.degrees((P(l + "UpLeg") - P(l + "Leg")).angle(P(l + "Foot") - P(l + "Leg")))))
    erros = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        c = B @ (O + MANOPLA[l])
        y_t = (R @ (F - U * 0.35)).normalized(); p_t = R @ (-U)
        Rm = quadro_mao(l, y_t, p_t)
        no = c - p_t * (R_MANOPLA + 0.024)
        alvo = no - Rm @ OFF[l]
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") - U * 0.30 + fora * 0.30)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - alvo).length, 4)
    if DEDOS is None:
        for l in ("Left", "Right"): fechar_na_manopla(l, B @ (O + MANOPLA[l]), R_MANOPLA)
        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
    else:
        for n, e in DEDOS.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
        upd()
    return info, erros


# ---------------------------------------------------------------- peças paradas no repouso (filhas da BMX), pedivela em TH0
for n, o in PECAS.items(): o.matrix_world = M0[n]
upd()
C_W = O + CENTRO
_rot = Matrix.Translation(C_W) @ Matrix.Rotation(TH0, 4, 'X') @ Matrix.Translation(-C_W)
for n in GIRA_PEDIVELA: PECAS[n].matrix_world = _rot @ M0[n]
for l, n in PEDAIS.items():
    m = M0[n].copy(); m.translation = M0[n].translation + (pedal_b(l, TH0) - (O + PEDAL0[l])); PECAS[n].matrix_world = m
upd()
LOC_PECAS = {n: o.matrix_local.copy() for n, o in PECAS.items()}

# alcance do braço SUAVE: mede quanto o quadril precisa ir até as manoplas em cada quadro e aplica isso filtrado no tempo
# (gaussiana σ = 2 q) — a correção quadro a quadro ligava/desligava e dava tremor (medido: até 91 mm num quadro, 0 no seguinte)
BR.animation_data_create(); BR.animation_data.action = None
# 3 passadas: mede o que falta COM a correção suave já aplicada e soma o resíduo suavizado — converge para poucos mm, sem degrau
for passada in range(3):
    _vec = {}
    for i in range(N):
        BR.matrix_world = B4(i) @ BR0; upd(); pose(i); _vec[i] = DIAG["vec"].copy()
    for i in range(N):
        acc = Vector(); wsum = 0.0
        for j in range(N):
            w = math.exp(-((i - j) ** 2) / (2 * 1.5 ** 2)); acc += _vec[j] * w; wsum += w
        CORR[i] = CORR.get(i, Vector()) + acc / wsum * 1.2
    LOG.append(f"alcance passada {passada} (mm, faltava): " + " ".join(f"q{i}:{_vec[i].length*1000:.0f}" for i in range(N) if _vec[i].length > 0.002))
LOG.append("correção suave final (mm): " + " ".join(f"q{i}:{CORR[i].length*1000:.0f}" for i in range(N) if CORR[i].length > 0.002))

# contato da sola quadro a quadro (1 mm de folga sobre o topo do pedal, no referencial da bike)
BR.animation_data_create(); BR.animation_data.action = None
for i in range(N):
    BR.matrix_world = B4(i) @ BR0; upd()
    for _ in range(12):
        pose(i); mudou = False
        for l in ("Left", "Right"):
            fs = folga_sola(l, i)
            if fs is not None and abs(fs - 0.001) > 0.001:
                AJ[(i, l)] = AJ.get((i, l), 0.0) - 0.8 * (fs - 0.001); mudou = True
        if not mudou: break

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
ob = bpy.data.actions.get(NOME + "_bike")
if ob: bpy.data.actions.remove(ob)
BR.animation_data.action = bpy.data.actions.new(NOME + "_bike"); BR.animation_data.action.use_fake_user = True
BR.rotation_mode = 'XYZ'
for i in range(N):
    BR.matrix_world = B4(i) @ BR0; upd()
    BR.keyframe_insert("location", frame=i); BR.keyframe_insert("rotation_euler", frame=i)
    for n, o in PECAS.items(): o.matrix_local = LOC_PECAS[n]
    info, erros = pose(i)
    for l in ("Left", "Right"):
        PIOR["torn_cima"] = min(PIOR["torn_cima"], info[l][1]); PIOR["torn_baixo"] = max(PIOR["torn_baixo"], info[l][1])
        if info[l][1] < -20: LOG.append(f"   ! q{i} tornozelo {l} {info[l][1]}° (joelho {info[l][2]}°)")
        PIOR["mao"] = max(PIOR["mao"], erros[l])
        fs = folga_sola(l, i)
        if fs is not None: PIOR["sola_min"] = min(PIOR["sola_min"], fs); PIOR["sola_max"] = max(PIOR["sola_max"], fs)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    hw = P("Hips"); LOG.append(f"   q{i:2d} quadril mundo y {hw.y - O.y:+.3f} z {hw.z - O.z:.3f} | resíduo do alcance {DIAG['falta']*1000:.0f} mm | pitch {cr(PITCH, i):5.1f}° traseira {altura_traseira(i)*100:5.1f} cm")
    if i in (0, 7, 11, 13, 15, 17, 19, 22, 24, 27, 29, 31, 33, 36, 41):
        fr_ = B4(i) @ Vector((O.x, _rf.y, O.z)); tr_ = B4(i) @ CONTATO_T
        sol = {l: folga_sola(l, i) for l in ("Left", "Right")}
        LOG.append(f"q{i:2d} roda tras {tr_.z*100:5.1f} cm  frente {fr_.z*100:5.1f} cm | tornozelo E {info['Left'][1]:+d}° D {info['Right'][1]:+d}° "
                   f"joelho E {info['Left'][2]}° D {info['Right'][2]}° | erroIK pé {max(info['Left'][0], info['Right'][0])*1000:.0f} mm "
                   f"mãos {erros['Left']*1000:.0f}/{erros['Right']*1000:.0f} mm | sola {sol['Left']*1000 if sol['Left'] is not None else -1:.1f}/{sol['Right']*1000 if sol['Right'] is not None else -1:.1f} mm")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = FPS
print(f"pedivela em {math.degrees(TH0):.0f}° (pé direito na frente) | entre-eixos {ENTRE_EIXOS:.2f} m | raio da roda {R_RODA:.3f}")
print(f"voo: q{VOO[0]}–q{VOO[1]} ({(VOO[1]-VOO[0])/FPS:.2f} s), altura máx da traseira {max(altura_traseira(i) for i in range(N))*100:.0f} cm")
print("tornozelo: − = ponta do pé para cima (lei ≤ 20°), + = para baixo (lei ≤ 35°)")
print("\n".join(LOG))
print(f"TODOS OS {N} QUADROS: tornozelo de {PIOR['torn_cima']}° (cima) a {PIOR['torn_baixo']:+d}° (baixo) | mão fora da manopla máx {PIOR['mao']*1000:.0f} mm | sola {PIOR['sola_min']*1000:.1f}…{PIOR['sola_max']*1000:.1f} mm")
