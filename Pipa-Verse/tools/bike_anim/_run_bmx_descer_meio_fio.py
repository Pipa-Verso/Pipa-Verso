ACAO = "bmx_descer_meio_fio"
# PULOS da BMX (13/10/2026, plano "Esportes e rodas", bloco 1): gerador paramétrico derivado do bmx_bunnyhop.py.
# ACAO (global) escolhe: bmx_pulo_rampa (48 q), bmx_aterrissagem (30 q), bmx_subir_meio_fio (36 q), bmx_descer_meio_fio (30 q).
# A bike é um corpo rígido que sobe/desce (altura do contato da roda de trás) e gira em volta desse contato (pitch); nos
# meios-fios o pitch sai da geometria (altura da roda da frente × da de trás, entre-eixos). O quadril do piloto é dado no
# referencial da bike (ele acompanha a bike) por Catmull-Rom; o alcance do braço é resolvido em 3 passadas suavizadas; pés nos
# pedais com a lei do tornozelo e sola pela malha; mão fechada na manopla (do sprint aprovado).
# CONFERÊNCIAS DENTRO DO GERADOR (uma passada só): tornozelo em todos os quadros, mão fora da manopla, sola, tremor,
# corpo×corpo e corpo×bike a cada 3 q, fotos das fases + zoom. Grava só "<ACAO>" (corpo) e "<ACAO>_bike" (BMX_Azul).
import bpy, math, os, bmesh
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
SPRINT = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\pedalar_bmx_sprint_APROVADA_fonte.py"
_s = open(SPRINT, encoding="utf-8").read()
_base = _s[:_s.index("DEDOS = None; LOG = []")]
_pecas = _s[_s.index("# ---- peças da BMX azul"):_s.index("def pecas_bmx(th, fr):")]
exec(compile(_base, SPRINT, "exec"), globals())
ACAO = globals().get("ACAO", "bmx_pulo_rampa"); FPS = 30
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"; os.makedirs(PASTA, exist_ok=True)

_cand = [(pedal_b("Right", th).y, th) for th in (math.pi / 2, -math.pi / 2)]
TH0 = min(_cand)[1]                                 # pedais nivelados, pé direito na frente


def cr(keys, f, i=1):
    ks = [(k[0], k[i]) for k in keys]
    if f <= ks[0][0]: return ks[0][1]
    if f >= ks[-1][0]: return ks[-1][1]
    for j in range(len(ks) - 1):
        if ks[j][0] <= f <= ks[j + 1][0]: break
    p0 = ks[max(0, j - 1)]; p1 = ks[j]; p2 = ks[j + 1]; p3 = ks[min(len(ks) - 1, j + 2)]
    t = (f - p1[0]) / (p2[0] - p1[0])
    m1 = (p2[1] - p0[1]) / max(1e-6, (p2[0] - p0[0])) * (p2[0] - p1[0]); m2 = (p3[1] - p1[1]) / max(1e-6, (p3[0] - p1[0])) * (p2[0] - p1[0])
    if abs(p1[1] - p2[1]) < 1e-9: m1 = m2 = 0.0
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * p1[1] + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2[1] + (t3 - t2) * m2


def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


# ---------------------------------------------------------------- bike (repouso FIXO gravado nas peças)
for _o in [bpy.data.objects["BMX_Azul"]] + list(bpy.data.objects["BMX_Azul"].children):
    if _o.animation_data and _o.animation_data.action: _o.animation_data.action.use_fake_user = True
# a BMX visível tem de estar no repouso (origem do Genies, sem giro) antes de medir as peças: o arquivo pode ter sido salvo
# no meio de uma animação da bike (foi o caso do bike_pulos.blend: bike 0,67 m acima do piloto)
_BR = bpy.data.objects["BMX_Azul"]
if _BR.animation_data and _BR.animation_data.action: _BR.animation_data.action.use_fake_user = True; _BR.animation_data.action = None
_BR.location = G.matrix_world.translation.copy(); _BR.rotation_euler = (0.0, 0.0, 0.0); upd()
exec(compile(_pecas, SPRINT, "exec"), globals())
_rb = CR_W[[n for n in CR_W if n.startswith("Back")][0]]; _rf = CR_W[[n for n in CR_W if n.startswith("Front")][0]]
CONTATO_T = Vector((O.x, _rb.y, O.z)); CONTATO_F = Vector((O.x, _rf.y, O.z)); LEE = abs(_rf.y - _rb.y)

# ---------------------------------------------------------------- roteiros
# QUAD: quadril no referencial da bike (y para trás, z altura); INC: fração da inclinação do tronco do pedalar em pé;
# HZ: altura do contato da roda de trás; FZ: altura do contato da roda da frente (meios-fios → pitch pela geometria);
# PITCH: dado direto (rampa / aterrissagem).
ACOES = {
    "bmx_pulo_rampa": dict(N=45, fotos=(0, 10, 16, 20, 26, 31, 38, 44),
        QUAD=[(0, 0.13, 0.80), (12, 0.13, 0.80), (16, 0.12, 0.88), (20, 0.11, 0.97), (24, 0.11, 0.94), (30, 0.12, 0.86), (38, 0.12, 0.84), (44, 0.12, 0.86)],
        INC=[(0, 1.15), (12, 1.2), (16, 0.95), (20, 0.75), (24, 0.85), (30, 1.0), (44, 1.0)],
        PITCH=[(0, 30), (20, 30), (26, 22), (32, 12), (40, 6), (44, 4)],
        HZ="rampa"),
    "bmx_aterrissagem": dict(N=30, fotos=(0, 6, 9, 12, 16, 22, 29),
        QUAD=[(0, 0.12, 0.86), (6, 0.12, 0.86), (11, 0.12, 0.80), (16, 0.12, 0.82), (22, 0.12, 0.86), (29, 0.12, 0.88)],
        INC=[(0, 1.0), (6, 1.0), (11, 1.22), (16, 1.15), (22, 1.0), (29, 1.0)],
        PITCH=[(0, 4), (6, 0), (29, 0)],
        HZ=[(0, 0.40), (3, 0.22), (6, 0.0), (29, 0.0)]),
    "bmx_subir_meio_fio": dict(N=36, fotos=(0, 8, 12, 16, 20, 24, 28, 35),
        QUAD=[(0, 0.12, 0.88), (8, 0.13, 0.84), (12, 0.17, 0.93), (17, 0.14, 0.89), (22, 0.12, 0.93), (26, 0.12, 0.85), (31, 0.12, 0.88), (35, 0.12, 0.88)],
        INC=[(0, 1.0), (8, 1.1), (12, 0.75), (17, 0.95), (22, 1.0), (26, 1.1), (35, 1.0)],
        FZ=[(0, 0.0), (8, 0.0), (14, 0.19), (17, 0.16), (20, 0.15), (35, 0.15)],
        HZ=[(0, 0.0), (19, 0.0), (22, 0.10), (25, 0.19), (28, 0.15), (35, 0.15)]),
    "bmx_descer_meio_fio": dict(N=30, fotos=(0, 6, 10, 13, 16, 21, 29),
        QUAD=[(0, 0.12, 0.88), (6, 0.14, 0.86), (10, 0.14, 0.81), (13, 0.12, 0.86), (16, 0.12, 0.81), (21, 0.12, 0.88), (29, 0.12, 0.88)],
        INC=[(0, 1.0), (6, 1.05), (10, 1.15), (13, 1.0), (16, 1.1), (21, 1.0), (29, 1.0)],
        FZ=[(0, 0.15), (6, 0.15), (10, 0.0), (29, 0.0)],
        HZ=[(0, 0.15), (12, 0.15), (16, 0.0), (29, 0.0)]),
}
A = ACOES[ACAO]; N = A["N"]; QUAD, INC = A["QUAD"], A["INC"]
RAMPA_ANG = 30.0; Z_RAMPA = LEE * math.sin(math.radians(RAMPA_ANG))   # altura da frente sobre a traseira com a bike na rampa


def altura_tras(f):
    if A["HZ"] == "rampa":
        # bike parada no lábio da rampa (fundo da rampa em z 0: traseira a 0 na rampa); depois do pop (q20) voa: vz 2,5 m/s
        # (vz 3,9 m/s: pico 0,78 m no q32, toca o chão do pé da rampa (−0,195) no q45)
        if f <= 20: return 0.0
        t = (f - 20) / FPS; return (3.9 * t - 9.81 * t * t / 2) * ss((f - 20) / 3.0)
    return cr(A["HZ"], f)


def pitch(f):
    if "PITCH" in A: return math.radians(cr(A["PITCH"], f))
    fz = cr(A["FZ"], f); hz = altura_tras(f)
    return math.asin(max(-1.0, min(1.0, (fz - hz) / LEE)))


LIM_PITCH = 32.0 if ACAO == "bmx_pulo_rampa" else 25.0        # rampa de 30°; meio-fio/pouso nunca passam de 25°
_pmax = max(abs(math.degrees(pitch(f))) for f in range(N))
if _pmax > LIM_PITCH: raise RuntimeError(f"{ACAO}: inclinação da bike {_pmax:.1f}° passa do limite físico {LIM_PITCH}° — abortado, nada gravado")


def B4(f):
    return Matrix.Translation(U * altura_tras(f)) @ Matrix.Translation(CONTATO_T) @ Matrix.Rotation(pitch(f), 4, EIXO) @ Matrix.Translation(-CONTATO_T)


def Rb(f): return B4(f).to_3x3()


# ---------------------------------------------------------------- cenário de referência (rampa / meio-fio), só para ver
def malha(nome, verts, faces):
    ob = bpy.data.objects.get(nome)
    if ob is None:
        me = bpy.data.meshes.new(nome); ob = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in verts]
    for fc in faces: bm.faces.new([vs[i] for i in fc])
    bm.to_mesh(ob.data); bm.free(); ob.data.update(); ob.hide_set(True); ob.hide_viewport = False; ob.hide_render = True
    return ob


def caixa(nome, x0, x1, y0, y1, z0, z1):
    vs = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    return malha(nome, [O + Vector(v) for v in vs], [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)])


# rampa de 30°, 1,5 m: lábio no contato da roda da frente com a bike inclinada 30°; fundo 1,5 m atrás ao longo do plano
_lip = CONTATO_T + Vector((0, -LEE * math.cos(math.radians(RAMPA_ANG)), Z_RAMPA))
_fundo = _lip + Vector((0, 1.5 * math.cos(math.radians(RAMPA_ANG)), -1.5 * math.sin(math.radians(RAMPA_ANG))))
zb = _fundo.z
RAMPA = malha("Rampa", [Vector((x, _fundo.y, zb)) for x in (-0.5, 0.5)] + [Vector((x, _lip.y, _lip.z)) for x in (-0.5, 0.5)] + [Vector((x, _lip.y, zb)) for x in (-0.5, 0.5)],
              [(0, 1, 3, 2), (2, 3, 5, 4), (0, 2, 4), (1, 5, 3), (0, 4, 5, 1)])
MEIO_SOBE = caixa("MeioFio", -0.6, 0.6, CONTATO_F.y - 1.2, CONTATO_F.y - 0.05, 0.0, 0.15)   # degrau à frente da roda da frente
MEIO_DESCE = caixa("MeioFio_descer", -0.6, 0.6, CONTATO_T.y + 0.05, CONTATO_T.y + 1.2, 0.0, 0.15)   # degrau sob a traseira
for ob in (RAMPA, MEIO_SOBE, MEIO_DESCE): ob.hide_set(True)
if ACAO == "bmx_pulo_rampa": RAMPA.hide_set(False)
elif ACAO == "bmx_subir_meio_fio": MEIO_SOBE.hide_set(False)
elif ACAO == "bmx_descer_meio_fio": MEIO_DESCE.hide_set(False)


# ---------------------------------------------------------------- pose (do bunny hop)
DEDOS = None; LOG = []; AJ = {}; DIAG = {}; CORR = {}
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
BRACO = {l: (P(l + "ForeArm") - P(l + "Arm")).length + (P(l + "Hand") - P(l + "ForeArm")).length + 0.10 for l in ("Left", "Right")}
CORPO = bpy.data.objects["Default"]
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
DONO = [_GR[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in CORPO.data.vertices]
VPE = {l: [i for i, d in enumerate(DONO) if d.startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}


def pedal_w(l, f): return B4(f) @ pedal_b(l, TH0)


def folga_sola(l, f):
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
    B = B4(f); R = Rb(f); inc = cr(INC, f); pit = pitch(f)
    hy, hz = cr(QUAD, f, 1), cr(QUAD, f, 2)
    Mh = Wm("Hips"); Mh.translation = B @ (O + Vector((0.0, hy, hz))) + CORR.get(f, Vector()); setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, 0.6 * pit))
    rotW("Hips", Quaternion(EIXO, math.radians(-INCL_TRONCO[0] * inc)))
    rotW("Spine1", Quaternion(EIXO, math.radians(-INCL_TRONCO[1] * inc)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-INCL_TRONCO[2] * inc)))
    DIAG["falta"] = 0.0; DIAG["vec"] = Vector()
    for _ in range(6):
        falta = 0.0; dirs = Vector()
        for l in ("Left", "Right"):
            ombro = P(l + "Arm"); alvo_m = B @ (O + MANOPLA[l]) - (R @ (-U)) * (R_MANOPLA + 0.024)
            d = alvo_m - ombro; dmax = BRACO[l] * 0.97
            if d.length > dmax: falta = max(falta, d.length - dmax); dirs += d.normalized()
        if falta < 0.002: break
        DIAG["falta"] += falta; DIAG["vec"] += dirs.normalized() * falta
        Mh = Wm("Hips"); Mh.translation = Mh.translation + dirs.normalized() * falta; setW("Hips", Mh)
    # pescoço/cabeça levantam o olhar, mas dentro do limite humano (pescoço ≤ 28°, cabeça ≤ 25°: o tronco baixo não vira pescoço quebrado)
    olhar = min(28.0, 14 + 0.5 * (sum(INCL_TRONCO) * inc - 30) - math.degrees(0.6 * pit) * 0.7)
    rotW("Neck", Quaternion(EIXO, math.radians(olhar)))
    rotW("Head", Quaternion(EIXO, math.radians(min(25.0, 12 + 0.5 * (sum(INCL_TRONCO) * inc - 30)))))
    info = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        phi = 10.0
        bola = pedal_w(l, f) + R @ (U * (0.025 + AJ.get((f, l), 0.0)))
        for _ in range(240):
            qf = Quaternion(EIXO, math.radians(-phi))
            tornozelo = bola - R @ (qf @ PE0[l])
            e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, P(l + "UpLeg") + R @ (F * 0.6 + fora * (0.16 if l == "Right" else 0.10) + U * 0.25))
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe = (R @ (qf @ PE0[l])).normalized()
            if N0[l] - math.degrees(canela.angle(pe)) >= -18 or phi >= 60: break
            phi += 0.25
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
        no = c - p_t * (R_MANOPLA + 0.024); alvo = no - Rm @ OFF[l]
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


# peças no repouso, pedivela em TH0
for n, o in PECAS.items(): o.matrix_world = M0[n]
upd()
C_W = O + CENTRO
_rot = Matrix.Translation(C_W) @ Matrix.Rotation(TH0, 4, 'X') @ Matrix.Translation(-C_W)
for n in GIRA_PEDIVELA: PECAS[n].matrix_world = _rot @ M0[n]
for l, n in PEDAIS.items():
    m = M0[n].copy(); m.translation = M0[n].translation + (pedal_b(l, TH0) - (O + PEDAL0[l])); PECAS[n].matrix_world = m
upd()
LOC_PECAS = {n: o.matrix_local.copy() for n, o in PECAS.items()}

# alcance suave (3 passadas)
BR.animation_data_create(); BR.animation_data.action = None
for passada in range(3):
    _vec = {}
    for i in range(N):
        BR.matrix_world = B4(i) @ BR0; upd(); pose(i); _vec[i] = DIAG["vec"].copy()
    if max(v.length for v in _vec.values()) < 0.002: break
    for i in range(N):
        acc = Vector(); wsum = 0.0
        for j in range(N):
            w = math.exp(-((i - j) ** 2) / (2 * 1.5 ** 2)); acc += _vec[j] * w; wsum += w
        CORR[i] = CORR.get(i, Vector()) + acc / wsum * 1.2
    LOG.append(f"alcance passada {passada} (mm, faltava): " + " ".join(f"q{i}:{_vec[i].length*1000:.0f}" for i in range(N) if _vec[i].length > 0.002))

# sola (1 mm sobre o pedal)
for i in range(N):
    BR.matrix_world = B4(i) @ BR0; upd()
    for _ in range(8):
        pose(i); mudou = False
        for l in ("Left", "Right"):
            fs = folga_sola(l, i)
            if fs is not None and abs(fs - 0.001) > 0.001:
                AJ[(i, l)] = AJ.get((i, l), 0.0) - 0.8 * (fs - 0.001); mudou = True
        if not mudou: break

# grava
old = bpy.data.actions.get(ACAO)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(ACAO); acao.use_fake_user = True; G.animation_data.action = acao
ob = bpy.data.actions.get(ACAO + "_bike")
if ob: bpy.data.actions.remove(ob)
BR.animation_data.action = bpy.data.actions.new(ACAO + "_bike"); BR.animation_data.action.use_fake_user = True
BR.rotation_mode = 'XYZ'
PIOR = {"tc": 0, "tb": 0, "mao": 0.0, "smin": 9.0, "smax": -9.0}; FORA = []
OS = ("Hips", "Head", "LeftHand", "RightHand", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg"); POSB = {}
for i in range(N):
    BR.matrix_world = B4(i) @ BR0; upd()
    BR.keyframe_insert("location", frame=i); BR.keyframe_insert("rotation_euler", frame=i)
    for n, o in PECAS.items(): o.matrix_local = LOC_PECAS[n]
    info, erros = pose(i)
    POSB[i] = {b: P(b) for b in OS}
    for l in ("Left", "Right"):
        PIOR["tc"] = min(PIOR["tc"], info[l][1]); PIOR["tb"] = max(PIOR["tb"], info[l][1]); PIOR["mao"] = max(PIOR["mao"], erros[l])
        if info[l][1] < -20 or info[l][1] > 35: FORA.append((i, l[0], info[l][1]))
        fs = folga_sola(l, i)
        if fs is not None: PIOR["smin"] = min(PIOR["smin"], fs); PIOR["smax"] = max(PIOR["smax"], fs)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    if i in A["fotos"]:
        tr_ = B4(i) @ CONTATO_T; fr_ = B4(i) @ CONTATO_F
        LOG.append(f"q{i:2d} tras {tr_.z*100:5.1f} cm frente {fr_.z*100:5.1f} cm pitch {math.degrees(pitch(i)):5.1f}° | tornozelo E {info['Left'][1]:+d}° D {info['Right'][1]:+d}° joelho E {info['Left'][2]}° D {info['Right'][2]}° | mãos {erros['Left']*1000:.0f}/{erros['Right']*1000:.0f} mm | alcance resíduo {DIAG['falta']*1000:.0f} mm")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = FPS

# tremor
trem = []
for b in OS:
    acc = [((POSB[min(k + 1, N - 1)][b] - POSB[k][b]) - (POSB[k][b] - POSB[max(k - 1, 0)][b])) for k in range(N)]
    for k in range(1, N - 1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))

# corpo×corpo (membro dentro do resto do corpo) e corpo×bike (menor distância fora dos contatos permitidos), a cada 3 q
DIRS = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
MEMB = {}
for l in ("Left", "Right"):
    MEMB[l + "Braco"] = ((l + "Hand", l + "ForeArm", l + "Arm"), l + "Arm", 0.10)
    MEMB[l + "Perna"] = ((l + "Foot", l + "ToeBase", l + "Leg", l + "UpLeg"), l + "UpLeg", 0.12)
PECAS_M = [o.name for o in BR.children if o.type == "MESH"]
def permitido(n, peca):
    if "Hand" in n and peca.startswith("Grip"): return True
    if ("Foot" in n or "Toe" in n) and peca.startswith("Pedal"): return True
    if peca.startswith("Seat") and (n.startswith("Hips") or "UpLeg" in n or n.startswith("Spine")): return True
    return False
pen = (0.0, ""); bikemin = (9.0, "")
for fr in range(0, N, 3):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    me = CORPO.evaluated_get(dg).to_mesh(); Mc = CORPO.matrix_world; vs = [Mc @ v.co for v in me.vertices]; polys = [tuple(p.vertices) for p in me.polygons]; CORPO.evaluated_get(dg).to_mesh_clear()
    for nome, (partes, junta, raio) in MEMB.items():
        jt = P(junta)
        tris = [p for p in polys if not any(DONO[i].startswith(partes) or (vs[i] - jt).length < raio - 0.01 for i in p)]
        arv = BVHTree.FromPolygons(vs, tris)
        for i, d in enumerate(DONO):
            if not d.startswith(partes) or (vs[i] - jt).length < raio: continue
            loc, nrm, idx, dist = arv.find_nearest(vs[i])
            if loc is None or (vs[i] - loc).dot(nrm) >= 0 or dist <= pen[0]: continue
            n = sum(1 for dd in DIRS if (h := arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
            if n >= 5: pen = (dist, f"q{fr} {d}>{DONO[tris[idx][0]]}")
    arvb = {}
    for nm in PECAS_M:
        o = bpy.data.objects[nm]; m = o.evaluated_get(dg).to_mesh()
        arvb[nm] = BVHTree.FromPolygons([o.matrix_world @ v.co for v in m.vertices], [tuple(p.vertices) for p in m.polygons]); o.evaluated_get(dg).to_mesh_clear()
    for i, p in enumerate(vs):
        for nm, t in arvb.items():
            if permitido(DONO[i], nm): continue
            r = t.find_nearest(p, 0.03)
            if r[0] is not None and r[3] < bikemin[0]: bikemin = (r[3], f"q{fr} {DONO[i]}×{nm}")
sc.frame_set(0)

# fotos (lado, 3/4) + zoom mão/pé/virilha
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 640, 760
for fr in A["fotos"]:
    sc.frame_set(fr); upd()
    for vista, d in (("lado", Vector((1, 0, 0.12))), ("tres4", Vector((0.7, -0.7, 0.3)))):
        rv.view_location = (G.matrix_world @ G.pose.bones['Hips'].head) + Vector((0, -0.2, -0.15)); rv.view_distance = 2.9; rv.view_perspective = 'PERSP'
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"{ACAO}_{vista}_{fr:02d}.png"))
zf = A["fotos"][len(A["fotos"]) // 2]
for fr in (A["fotos"][1], zf, A["fotos"][-2]):
    sc.frame_set(fr); upd()
    for nome, osso, d, dist in (("mao", "RightHand", Vector((0.9, -0.5, 0.4)), 0.55), ("pe", "RightFoot", Vector((1, -0.3, 0.1)), 0.6), ("virilha", "Hips", Vector((0.8, -0.8, -0.2)), 0.9)):
        rv.view_location = G.matrix_world @ G.pose.bones[osso].head; rv.view_distance = dist; rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"{ACAO}_zoom_{nome}_{fr:02d}.png"))
sp.overlay.show_overlays = True; sc.frame_set(0)

print("\n".join(LOG))
print(f"RESUMO {ACAO} ({N} q): tornozelo {PIOR['tc']}…{PIOR['tb']:+d}° {'OK' if not FORA else 'FORA ' + str(FORA[:6])} | mão fora da manopla máx {PIOR['mao']*1000:.0f} mm | sola {PIOR['smin']*1000:.1f}…{PIOR['smax']*1000:.1f} mm | tremor {len(trem)} {trem[:5]} | membro dentro do corpo {pen[0]*100:.1f} cm {pen[1]} | corpo×bike mínimo {bikemin[0]*1000:.1f} mm {bikemin[1]}")

# ---------------------------------------------------------------- biomecânica (todas as juntas contra limites humanos)
exec(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read())
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
_bio = Biomecanica(G); _pior, _fora = _bio.conferir_acao(ACAO, passo=1)
G.animation_data.action = acao; sc.frame_set(0)
print(f"{ACAO}: " + Biomecanica.resumo(_pior, _fora))
BR.animation_data.action = bpy.data.actions[ACAO + "_bike"]; sc.frame_set(0); upd()
