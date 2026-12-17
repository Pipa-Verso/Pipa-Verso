# 20/10/2026 — Reelo Pipas: o avatar do jogador SEGURA O BAÚ da loja (Assets/PipaVerse/Lojas/Bau/Bau_Loja.glb, 74 × 45 × 64 cm)
# com as duas mãos na frente do corpo, como uma pessoa segura uma caixa grande: palmas espalmadas nas laterais, na parte de
# baixo e de trás do baú (perto do corpo), cotovelos dobrados e abertos, ombros levemente à frente (abraçando), tronco
# levemente para trás com a bacia à frente (contrapeso), cabeça olhando um pouco para baixo. Ciclo de 2 s com respiração leve.
# Método das aprovadas (segurar_pipa / segurar_foto): ajudantes de IK da base aprovada, pés no chão (tornozelo na lei).
# Giro mão×antebraço repartido nos ForeArmTwist1/2/3Bind (¼ ½ ¾) — a pele só segue os Twist (lei dos membros).
# Contato medido na MALHA: mão encostando no baú (0–8 mm), nada atravessando; tronco × baú com folga.
import bpy, math, json, os, sys
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/loja/poses"
BASE = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos/base/segurar_pipa_aprovada_fonte.py"
g = {"SO_DEFINIR": True}
try: exec(compile(open(BASE, encoding="utf-8").read(), BASE, "exec"), g)
except RuntimeError as e:
    if str(e) != "SO_DEFINIR": raise
for k in ("G", "P", "Wm", "setW", "rotW", "ik2", "upd", "O", "F", "L", "U", "EIXO", "D_BOLA", "RF", "quadro_mao", "tornozelo_pitch",
          "tz_de", "fora_de", "HZ", "LAT_PE", "MESH", "DONO"):
    globals()[k] = g[k]
velho = bpy.data.objects.get("pipa_loja_ref")
if velho:
    for c in list(velho.children): bpy.data.objects.remove(c, do_unlink=True)
    bpy.data.objects.remove(velho, do_unlink=True)
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/animacao")
import importlib, biomecanica; importlib.reload(biomecanica)
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
BIO = biomecanica.Biomecanica(G)          # no repouso
sc = bpy.context.scene
N = 60
PRM = dict(gap_tronco=0.012, tilt=4.0, y_mao=0.165, z_mao=0.075, cot=38.0, incl_tronco=7.5, bacia=0.014, clav=8.0,
           dedos_baixo=12.0, esc=1.0)
if os.path.exists(os.path.join(AQUI, "prm_bau.json")): PRM.update(json.load(open(os.path.join(AQUI, "prm_bau.json"))))
PRM.update(globals().get("PRM_EXTRA", {}))
ESC = PRM["esc"]; print("PRM", PRM)

# ---- baú: pai vazio com todas as peças do glb (posições locais preservadas); BVH no espaço do baú
col = bpy.data.collections["bau_ref"]
pai = bpy.data.objects.get("bau_ref_pai")
if pai is None:
    pai = bpy.data.objects.new("bau_ref_pai", None); col.objects.link(pai); pai.empty_display_size = 0.2
    for o in col.objects:
        if o is not pai and o.parent is None: o.parent = pai; o.matrix_parent_inverse = Matrix.Identity(4)
pai.animation_data_clear(); pai.matrix_world = Matrix.Identity(4); upd()
dg = bpy.context.evaluated_depsgraph_get()
vs, fs = [], []
for o in col.all_objects:
    if o.type != 'MESH': continue
    me = o.evaluated_get(dg).to_mesh(); M = o.matrix_world; k = len(vs)
    vs += [M @ v.co for v in me.vertices]; fs += [tuple(k + i for i in p.vertices) for p in me.polygons]
    o.evaluated_get(dg).to_mesh_clear()
BVH_BAU = BVHTree.FromPolygons(vs, fs)
XS = [v.x for v in vs]; X_LADO = max(XS)
def lateral_em(sx, y, z):
    """x da parede lateral (lado sx) na altura/profundidade (y, z) do baú: raio vindo de fora"""
    hit = BVH_BAU.ray_cast(Vector((sx * 0.6, y, z)), Vector((-sx, 0, 0)))
    return hit[0].x if hit[0] else sx * 0.35
TRAS_Y = max(v.y for v in vs)            # face de trás do baú (local +Y vai para o corpo)

TWB = ("ForeArmTwist1Bind", "ForeArmTwist2Bind", "ForeArmTwist3Bind"); TWF = (0.25, 0.5, 0.75)
def bau_matriz(fr, back):
    fase = 2 * math.pi * fr / N
    R = Matrix((L, -F, U)).transposed()                                          # local -Y (fechadura) para a frente
    R = Quaternion(L, math.radians(-PRM["tilt"])).to_matrix() @ R                 # topo um pouco para o corpo
    M = R.to_4x4() @ Matrix.Scale(ESC, 4); M.translation = O + F * (back + TRAS_Y * ESC) + U * (ZB + 0.004 * math.sin(fase))
    return M

def malha():
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world
    pts = [W @ v.co for v in me.vertices]; MESH.evaluated_get(dg).to_mesh_clear(); return pts
def assinado(p_loc):
    co, n, i, d = BVH_BAU.find_nearest(p_loc)
    if co is None: return 9.0
    return (d if (p_loc - co).dot(n) >= 0 else -d) * ESC
def medir(Mb, filtro):
    inv = Mb.inverted(); pts = malha(); best = 9.0
    for i, p in enumerate(pts):
        if filtro(DONO[i]): best = min(best, assinado(inv @ p))
    return best
E_MAO = lambda l: (lambda n: n.startswith(l + "Hand") or n.startswith(l + "ForeArm"))
E_TRONCO = lambda n: not (("Arm" in n) or ("Hand" in n))
E_BRACO = lambda l: (lambda n: n.startswith(l + "Arm") or n.startswith(l + "ForeArm"))

def tronco_pernas(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / N
    Mh = Wm("Hips"); Mh.translation = O + F * PRM["bacia"] + U * (HZ + 0.010 + 0.003 * math.sin(fase) - O.z); setW("Hips", Mh)
    inc = PRM["incl_tronco"] + 0.5 * math.sin(fase)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(inc / 3)))       # + = para trás
    rotW("Neck", Quaternion(EIXO, math.radians(-(inc * 0.6 + 5.0))))                              # olha o baú
    rotW("Head", Quaternion(EIXO, math.radians(-(inc * 0.4 + 5.0))))
    for l in ("Left", "Right"):
        rotW(l + "Shoulder", Quaternion(U, math.radians(-PRM["clav"] if l == "Left" else PRM["clav"])))   # ombro à frente
        fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.12
        b = O + F * (D_BOLA + (0.02 if l == "Left" else -0.02)) + L * ((LAT_PE + 0.01) if l == "Left" else -(LAT_PE + 0.01)) + U * 0.014
        p = 0.0; a = tornozelo_pitch(b, p)
        for _ in range(40):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if tz_de(l, p) <= 18.0 or p >= 40: break
            p += 1.0; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))

def ponto_mao(l, Mb, dx):
    sx = 1.0 if l == "Left" else -1.0                                             # local +X = esquerda do avatar
    x = lateral_em(sx, PRM["y_mao"], PRM["z_mao"])
    return Mb @ Vector((x + sx * dx / ESC, PRM["y_mao"], PRM["z_mao"]))

DEDOS = ("Index", "Middle", "Ring", "Pinky")
def por_dedos(l, c, pol):
    for d in DEDOS:
        for k, ang in ((1, c), (2, c * 0.8), (3, c * 0.5)):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    pb = G.pose.bones[f"{l}HandThumb1"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = tuple(math.radians(x) for x in pol[:3])
    for k, ang in ((2, pol[3]), (3, pol[3] * 0.7)):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    upd()

def braco(l, Mb, dx, dedos_prm):
    fora = fora_de(l); sh = P(l + "Arm")
    alvo = ponto_mao(l, Mb, dx)
    eixo = (alvo - sh).normalized()
    polo = sh - U * 0.30 + fora * 0.32 - F * 0.12                                 # cotovelos abertos e para trás
    for b in TWB: G.pose.bones[l + b].matrix_basis.identity()
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
    Xb, Yb, Zb = [Vector(Mb.to_3x3().col[k]).normalized() for k in range(3)]
    n_par = Xb * (1.0 if l == "Left" else -1.0)                                   # normal da parede (para fora)
    ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    dedos = (ante - n_par * ante.dot(n_par)).normalized()                         # dedos no plano da parede, seguindo o antebraço
    dedos = Quaternion(n_par, math.radians(PRM["dedos_baixo"] * (1 if l == "Left" else -1))) @ dedos
    if dedos.dot(Zb) > -0.0 and False: pass
    palma = -n_par
    Rm = quadro_mao(l, dedos, palma)
    Mh = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh.to_scale().to_4d()))
    # giro mão × antebraço → Twist 1/4, 1/2, 3/4 (a mão fica na orientação certa; o osso ForeArm não torce)
    Rf = Wm(l + "ForeArm").to_3x3().normalized(); q = (Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
    tw = 2 * math.atan2(q.y, q.w)
    if tw > math.pi: tw -= 2 * math.pi
    if tw < -math.pi: tw += 2 * math.pi
    Mh = Wm(l + "Hand")
    for b, fr_ in zip(TWB, TWF): rotW(l + b, Quaternion(ante, tw * fr_))
    setW(l + "Hand", Mh)
    por_dedos(l, *dedos_prm)
    return math.degrees(tw)

def torcao_par(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = Wm(a).to_3x3().normalized(); wb = Wm(b).to_3x3().normalized(); q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180

# ---- quadro 0: altura do baú (cotovelo dobrado PRM.cot) e distância do corpo (folga do tronco)
tronco_pernas(0)
ZB = 0.8
la = (P("LeftForeArm") - P("LeftArm")).length; lb = (P("LeftHand") - P("LeftForeArm")).length
alc = math.sqrt(la * la + lb * lb + 2 * la * lb * math.cos(math.radians(PRM["cot"])))
BACK = 0.10; DX = {"Left": 0.040, "Right": 0.040}
for _ in range(3):
    lo, hi = 0.3, 1.4
    for _ in range(30):
        ZB = (lo + hi) / 2; d = (ponto_mao("Left", bau_matriz(0, BACK), DX["Left"]) - P("LeftArm")).length
        if d > alc: lo = ZB
        else: hi = ZB
    lo2, hi2 = 0.0, 0.3
    for _ in range(14):
        BACK = (lo2 + hi2) / 2
        if medir(bau_matriz(0, BACK), E_TRONCO) < PRM["gap_tronco"]: lo2 = BACK
        else: hi2 = BACK
    BACK = hi2
    for l in ("Left", "Right"):
        for _ in range(3):
            braco(l, bau_matriz(0, BACK), DX[l], (0, (0, 0, 0, 0))); s = medir(bau_matriz(0, BACK), E_MAO(l)); DX[l] -= (s - 0.002)
print(f"baú: frente da barriga +{BACK*100:.1f} cm, base a {ZB*100:.1f} cm do chão, topo a {(ZB+max(v.z for v in vs)*ESC)*100:.1f} cm; escala {ESC}")

# ---- dedos/polegar: busca no quadro 0 (encostar sem atravessar)
DPRM = {}
Mb0 = bau_matriz(0, BACK)
for l in ("Left", "Right"):
    for _ in range(4):
        braco(l, Mb0, DX[l], (0, (0, 0, 0, 0))); s = medir(Mb0, E_MAO(l)); DX[l] -= (s - 0.002)
    melhor = None
    for c in (0, 4, 8, 12):
        for t1x in (-20, -10, 0, 10):
            for t1z in (-20, 0, 20):
                for t2 in (0, 10):
                    braco(l, Mb0, DX[l], (c, (t1x, 0, t1z, t2))); s = medir(Mb0, E_MAO(l))
                    if s < -0.0005: continue
                    nota = -c * 0.2 + abs(t1x) * 0.02 + abs(t1z) * 0.02
                    if melhor is None or nota < melhor[0]: melhor = (nota, c, (t1x, 0, t1z, t2), s)
    DPRM[l] = (melhor[1], melhor[2]) if melhor else (0, (0, 0, 0, 0))
    print(l, "dedos", DPRM[l], "dx", round(DX[l], 4), "folga", round(melhor[3] * 1000, 1) if melhor else None)

NOME = PRM.get("nome", "segurar_bau")
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
rel = []; CONT = {"Left": [9, -9], "Right": [9, -9]}; TRONCO = 9.0; BRACOS = 9.0; TOR = {}
for fr in range(N):
    tronco_pernas(fr)
    Mb = bau_matriz(fr, BACK)
    for l in ("Left", "Right"):
        braco(l, Mb, DX[l], DPRM[l])
        if fr % 10 == 0:                                   # ajuste fino do encosto (respiração)
            s = medir(Mb, E_MAO(l))
            if s < 0.0005 or s > 0.006: DX[l] -= (s - 0.002); braco(l, Mb, DX[l], DPRM[l])
    upd()
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    pai.matrix_world = Mb; pai.keyframe_insert("location", frame=fr); pai.keyframe_insert("rotation_euler", frame=fr)
    if fr % 5 == 0:
        for l in ("Left", "Right"):
            s = medir(Mb, E_MAO(l)); CONT[l][0] = min(CONT[l][0], s); CONT[l][1] = max(CONT[l][1], s)
            BRACOS = min(BRACOS, medir(Mb, E_BRACO(l)))
            for ta, tb in ((l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), (l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"),
                           (l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"), (l + "ForeArmTwist3Bind", l + "Hand")):
                k = l + "_" + tb.replace(l, "").replace("Bind", ""); TOR[k] = max(TOR.get(k, 0), abs(torcao_par(ta, tb)))
        TRONCO = min(TRONCO, medir(Mb, E_TRONCO))
    Mo = Matrix((-L, U, F)).transposed().to_4x4(); Mo.translation = O
    loc, q, s_ = (Mo.inverted() @ Mb).decompose()
    rel.append(dict(pos=[round(loc.x, 5), round(loc.y, 5), round(loc.z, 5)], rot=[round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)]))
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
json.dump(dict(acao=NOME, quadros=N, escala_bau=ESC, quadros_bau=rel, nota="referencial do avatar: origem nos pés, x direita, y cima, z frente"),
          open(os.path.join(AQUI, NOME + "_bau_na_mao.json"), "w"))
for l in ("Left", "Right"): print(f"{l}: mão×baú {CONT[l][0]*1000:.1f}…{CONT[l][1]*1000:.1f} mm")
print(f"tronco×baú mín {TRONCO*1000:.1f} mm; braços×baú mín {BRACOS*1000:.1f} mm")
print("torção por junta (máx):", {k: round(v, 1) for k, v in TOR.items()})
# biomecânica em todos os quadros
ad = G.animation_data
pior, fora = BIO.conferir_acao(NOME, passo=1)
ad.action = acao; sc.frame_set(0)
print(biomecanica.Biomecanica.resumo(pior, fora))
print({k: v for k, v in sorted(pior.items())})
