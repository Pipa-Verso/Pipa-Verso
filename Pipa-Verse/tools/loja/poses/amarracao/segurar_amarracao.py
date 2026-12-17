# 20/10/2026 — Reelo Pipas: o avatar SEGURA A AMARRAÇÃO (linha de cabresto/amarração, material Pipa_linha da pipa realista
# aprovada) como quem mostra um feixe de linha: mão ESQUERDA fechada no meio do feixe (pegada cilíndrica aprovada: envolver()
# da subir_escada_mao), mão DIREITA em pinça (polegar + indicador, como segurar_foto_APROVADA) esticando um pedaço da linha
# para a direita, tudo na frente do peito. Pernas/tronco/cabeça = método da segurar_foto_APROVADA (pés no chão, respiração).
# Giro mão×antebraço repartido nos ForeArmTwist1/2/3Bind (¼ ½ ¾). Grava a ação "segurar_amarracao" (60 q, laço de 2 s).
import bpy, bmesh, math, json, os, random, sys
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/loja/poses/amarracao"
FM = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
G0 = bpy.data.objects["Genies"]; G0.animation_data.action = None
for pb in G0.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
# ajudantes da segurar_foto_APROVADA (pés, quadro da mão, pulso, malha)
exec(open(FM + "/segurar_foto.py", encoding="utf-8").read().split("foto = criar_foto()")[0])
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
# pegada cilíndrica aprovada (subir_escada_mao)
FONTE = "D:/Pipa Verse/Pipa-Verse/tools/animacao/base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g2 = {}; exec(compile(src, FONTE, "exec"), g2)
OFF = g2["OFF"]
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/animacao")
import importlib, biomecanica; importlib.reload(biomecanica)
BIO = biomecanica.Biomecanica(G)
sc = bpy.context.scene
N = 60

# ---------------------------------------------------------------- referencial do feixe
HIP0 = P("Hips")
A = (L * 0.85 + F * 0.30).normalized()                     # eixo do feixe: +A = para a esquerda e um pouco à frente
Dd = U.cross(A).normalized()
if Dd.dot(F) < 0: Dd = -Dd                                 # Dd = para a frente (perpendicular ao feixe)
Zz = A.cross(Dd).normalized()
if Zz.dot(U) < 0: Zz = -Zz
GRIP0 = Vector((HIP0.x, HIP0.y, 0)) + F * 0.34 + L * 0.07 + U * 1.03   # centro da pegada da mão esquerda
X_ESQ, X_DIR = 0.050, -0.120                               # feixe: de 5 cm à esquerda da mão até 12 cm à direita
R_FIO = 0.00055                                            # fio de 1,1 mm
RAIO = 0.0105                                              # raio do feixe (meada redonda de ~2,1 cm)

def feixe_matriz(fr):
    fase = 2 * math.pi * fr / N
    M = Matrix((A, Dd, Zz)).transposed().to_4x4()
    M.translation = GRIP0 + U * (0.003 * math.sin(fase)) + F * (0.002 * math.sin(fase + 0.4))
    return M

# ---------------------------------------------------------------- malha do feixe (fios de verdade, nada de low poly)
def material_linha():
    m = bpy.data.materials.get("Pipa_linha")
    if m is None:
        with bpy.data.libraries.load("D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/Pipa_Realista_APROVADO_2026-10-17.blend") as (a, b):
            b.materials = ["Pipa_linha"]
        m = bpy.data.materials.get("Pipa_linha")
    return m

def curva_obj(nome, splines, ciclico, res=3):
    velho = bpy.data.objects.get(nome)
    if velho:
        cu_old = velho.data; bpy.data.objects.remove(velho, do_unlink=True)
        if cu_old.users == 0: bpy.data.curves.remove(cu_old)
    cu = bpy.data.curves.new(nome, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = R_FIO; cu.bevel_resolution = res
    cu.use_fill_caps = True
    for pts, cic in zip(splines, ciclico):
        sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
        for p, v in zip(sp.points, pts): p.co = (v[0], v[1], v[2], 1)
        sp.use_cyclic_u = cic
    ob = bpy.data.objects.new(nome, cu); sc.collection.objects.link(ob)
    cu.materials.append(material_linha())
    return ob

def gerar_feixe():
    """meada redonda: cada volta do fio sai de um ponto p da seção, corre o feixe e volta pelo ponto oposto −p
    (as pontas viram alças arredondadas); duas amarrações de 7 voltas apertam o feixe perto das pontas"""
    rnd = random.Random(7)
    loops = []
    RR = RAIO - R_FIO * 1.2
    def cintura(x):
        s = 1.0
        for xa in (X_ESQ - 0.022, X_DIR + 0.024):
            s -= 0.22 * math.exp(-((x - xa) / 0.006) ** 2)
        return s
    for i in range(46):                                    # 46 voltas da meada
        while True:
            dy, dz = rnd.uniform(-1, 1), rnd.uniform(-1, 1)
            if 0.09 <= dy * dy + dz * dz <= 1: break
        py, pz = dy * RR, dz * RR; r = math.hypot(py, pz)
        x0, x1 = X_DIR + r * 0.8 + rnd.uniform(0, 0.003), X_ESQ - r * 0.8 - rnd.uniform(0, 0.003)
        ph = rnd.uniform(0, 6.28); pts = []; n_reto = 110
        for sinal, xa, xb, ex, e0 in ((1, x0, x1, x1, 1), (-1, x1, x0, x0, -1)):
            for k in range(n_reto + 1):
                x = xa + (xb - xa) * k / n_reto; s = cintura(x); w = 0.0002 * math.sin(45 * x + ph + sinal)
                pts.append((x, sinal * py * s + w, sinal * pz * s))
            for k in range(1, 20):                         # alça da ponta: meia volta de p para −p
                a = math.pi * k / 20; s = cintura(ex)
                pts.append((ex + e0 * r * 0.8 * math.sin(a), sinal * py * s * math.cos(a), sinal * pz * s * math.cos(a)))
        loops.append(pts)
    amarras = []
    for xa in (X_ESQ - 0.022, X_DIR + 0.024):
        ra = RAIO * 0.78 + R_FIO * 0.9
        pts = []; voltas = 7; n = voltas * 40
        for k in range(n + 1):
            t = k / n; a = 2 * math.pi * voltas * t
            pts.append((xa - 0.0055 + 0.011 * t, ra * math.cos(a), ra * math.sin(a)))
        amarras.append(pts)
    return curva_obj("amarracao_feixe", loops + amarras, [True] * len(loops) + [False] * len(amarras))

feixe = gerar_feixe()
PONTA_LOCAL = Vector((X_DIR + 0.001, 0.0, 0.0))       # onde o pedaço solto sai do feixe (ponta direita)

# ---------------------------------------------------------------- BVH do feixe (contato na MALHA)
def bvh_feixe():
    dg = bpy.context.evaluated_depsgraph_get(); ev = feixe.evaluated_get(dg); me = ev.to_mesh()
    Mw = feixe.matrix_world
    vs = [Mw @ v.co for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]
    ev.to_mesh_clear(); return BVHTree.FromPolygons(vs, fs), len(vs)

# ---------------------------------------------------------------- mão esquerda: pegada no feixe
def dist_eixo_feixe(p, c):
    v = p - c; return (v - A * v.dot(A)).length
g2["dist_eixo"] = dist_eixo_feixe; g2["RAIO"] = RAIO

def quadro_pegada(theta):
    p_t = (U * math.cos(math.radians(theta)) + Dd * math.sin(math.radians(theta)))   # palma voltada para o feixe
    p_t = (p_t - A * p_t.dot(A)).normalized()
    y_t = A.cross(p_t).normalized()
    if y_t.dot(F) < 0 and theta > -60: y_t = -y_t
    return y_t, p_t

def por_mao(l, Rm):
    Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))

def torcao_mao(l):
    """giro mão×antebraço em volta do eixo do antebraço (graus), descontado o repouso"""
    ra = G.data.bones[l + "ForeArm"].matrix_local.to_3x3().normalized(); rb = G.data.bones[l + "Hand"].matrix_local.to_3x3().normalized()
    wa = Wm(l + "ForeArm").to_3x3().normalized(); wb = Wm(l + "Hand").to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180

def repartir_torcao(l):
    tw = math.radians(torcao_mao(l)); Mh = Wm(l + "Hand")
    for k, f in ((1, 0.25), (2, 0.5), (3, 0.75)):
        pb = G.pose.bones[f"{l}ForeArmTwist{k}Bind"]; pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = Quaternion((0, 1, 0), tw * f)
    upd(); setW(l + "Hand", Mh)
    return math.degrees(tw)

def colocar_esq(fr, theta, giro):
    Mf = feixe_matriz(fr); c = Mf.translation.copy()
    y_t, p_t = quadro_pegada(theta)
    Rm = quadro_mao("Left", y_t, p_t)
    no = c - p_t * (RAIO + 0.0235) + y_t * 0.016          # +2,5 mm: palma e ponta do indicador fora do feixe
    alvo = no - Rm @ OFF["Left"]
    sh = P("LeftArm"); eixo = (alvo - sh).normalized()
    polo0 = sh - U * 0.35 + L * 0.30 - F * 0.10
    polo = sh + Quaternion(eixo, math.radians(giro)) @ (polo0 - sh)
    e = ik2("LeftArm", "LeftForeArm", "LeftHand", alvo, polo)
    por_mao("Left", Rm)
    return e

def longe_corpo(l):
    """antebraço e mão longe do tronco: distância horizontal ao eixo quadril-pescoço (m)"""
    a, b = P("Hips"), P("Neck"); eixo = (b - a).normalized(); pen = 0.0
    for q, lim in (((P(l + "ForeArm") + P(l + "Hand")) * 0.5, 0.19), (P(l + "Hand"), 0.19), (P(l + "ForeArm"), 0.215),
                   (P(l + "ForeArm") * 0.8 + P(l + "Hand") * 0.2, 0.205)):
        v = q - a; d = (v - eixo * v.dot(eixo)).length
        pen += max(0.0, lim - d) * 400
    return pen
def bio_braco(l):
    m = BIO.medir(); pen = longe_corpo(l)
    for k, v in m.items():
        if not k.startswith(l): continue
        lo, hi = biomecanica.LIMITES[k.split('_', 1)[1]]
        pen += max(0, lo + 5 - v) + max(0, v - (hi - 5))
    return pen, m

# ---------------------------------------------------------------- mão direita: pinça na linha
PINCA = None
def dedos_pinca_dir(t1x, t1z, ic):
    l = "Right"
    for d, cv in (("Index", (ic, ic * 1.2, ic * 0.6)), ("Middle", (45, 60, 35)), ("Ring", (55, 68, 40)), ("Pinky", (62, 72, 45))):
        for k, ang in zip((1, 2, 3), cv):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    for k, rot in ((1, (t1x, -10, t1z)), (2, (15, 0, 0)), (3, (10, 0, 0))):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = tuple(math.radians(x) for x in rot)
    upd()

def ponta_ossos():
    return (G.matrix_world @ G.pose.bones["RightHandThumb3"].tail + G.matrix_world @ G.pose.bones["RightHandIndex3"].tail) * 0.5

def alvo_pinca(fr):
    Mf = feixe_matriz(fr); s = Mf @ PONTA_LOCAL
    return s, s + (-L * 0.20 + U * 0.035 + F * FWD_D)
FWD_D = -0.025

BETA = 0.0
def quadro_dir(phi, s, t):
    dedos = ((s - t).normalized() * math.cos(math.radians(BETA)) + F * math.sin(math.radians(BETA))).normalized()
    base = U - dedos * U.dot(dedos)
    palma = Quaternion(dedos, math.radians(phi)) @ (-base.normalized())
    palma = (palma - dedos * palma.dot(dedos)).normalized()
    return quadro_mao("Right", (dedos * 0.8 - U * 0.25).normalized() if False else dedos, palma)

def colocar_dir(fr, phi, giro, off_local=None):
    s, t = alvo_pinca(fr)
    Rm = quadro_dir(phi, s, t)
    sh = P("RightArm")
    if off_local is None: off_local = Vector((0, 0.085, 0))
    alvo = t - Rm @ off_local
    eixo = (alvo - sh).normalized()
    polo0 = sh - U * 0.35 - L * 0.28 - F * 0.08
    polo = sh + Quaternion(eixo, math.radians(giro)) @ (polo0 - sh)
    e = ik2("RightArm", "RightForeArm", "RightHand", alvo, polo)
    por_mao("Right", Rm)
    return e, Rm, t

# ---------------------------------------------------------------- corpo (método da segurar_foto_APROVADA)
def corpo(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / N
    Mh = Wm("Hips"); Mh.translation = O + U * (HZ + 0.003 * math.sin(fase) - O.z); setW("Hips", Mh)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-(1.0 + 0.5 * math.sin(fase)))))
    rotW("Neck", Quaternion(EIXO, math.radians(-12.0))); rotW("Head", Quaternion(EIXO, math.radians(-10.0)))
    rotW("Neck", Quaternion(U, math.radians(-4.0)))      # olhar um pouco para a linha esticada (direita)
    for l in ("Left", "Right"):
        fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.12
        b = O + F * (D_BOLA + (0.02 if l == "Left" else -0.03)) + L * (LAT_PE if l == "Left" else -LAT_PE) + U * 0.014
        p = 0.0; a = tornozelo_pitch(b, p)
        for _ in range(40):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if tz_de(l, p) <= 18.0 or p >= 40: break
            p += 1.0; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))

# ---------------------------------------------------------------- busca (no quadro 0): giro da mão e do cotovelo
feixe.matrix_world = feixe_matriz(0)
melhor_e = None
for theta in range(-70, 41, 10):
    for giro in (-40, -20, 0, 20, 40):
        corpo(0); e = colocar_esq(0, theta, giro)
        if e > 0.004: continue
        tw = abs(torcao_mao("Left")); pen, m = bio_braco("Left"); tw_, dob = pulso("Left")
        nota = pen * 10 + max(0, tw - 100) * 2 + tw * 0.05
        if melhor_e is None or nota < melhor_e[0]: melhor_e = (nota, theta, giro, round(tw), round(pen, 1))
print("esq: melhor (nota, theta, giro, torção, penal.)", melhor_e)
TH_E, GI_E = melhor_e[1], melhor_e[2]

melhor_d = None
for FWD_D, BETA in [(f_, b_) for f_ in (-0.03, 0.0, 0.03) for b_ in (0.0, 20.0, 40.0, 60.0)]:
  for phi in range(-90, 91, 15):
    for giro in (-40, -20, 0, 20, 40):
        corpo(0); colocar_esq(0, TH_E, GI_E)
        e, Rm, t = colocar_dir(0, phi, giro)
        if e > 0.004: continue
        tw = abs(torcao_mao("Right")); pen, m = bio_braco("Right")
        nota = pen * 10 + max(0, tw - 100) * 2 + tw * 0.05
        if melhor_d is None or nota < melhor_d[0]: melhor_d = (nota, phi, giro, round(tw), round(pen, 1), BETA, FWD_D)
print("dir: melhor (nota, phi, giro, torção, penal., beta)", melhor_d)
PH_D, GI_D, BETA, FWD_D = melhor_d[1], melhor_d[2], melhor_d[5], melhor_d[6]

# dedos da esquerda: pegada calculada uma vez e repetida (sem tremor)
corpo(0); colocar_esq(0, TH_E, GI_E)
g2["envolver"]("Left", feixe_matriz(0).translation.copy(), 1.0)
def dist_feixe_local(p, fr=0):
    """(distância à superfície do feixe, dentro?) pelo envelope redondo do feixe, no referencial dele"""
    q = feixe_matriz(fr).inverted() @ p
    x = max(X_DIR, min(X_ESQ, q.x)); r = math.hypot(q.y, q.z)
    if X_DIR <= q.x <= X_ESQ: return r - RAIO, r < RAIO
    return math.sqrt((q.x - x) ** 2 + max(0.0, r - RAIO) ** 2), False
def malha_mao(l, pref):
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); Wmx = MESH.matrix_world
    out = [Wmx @ me.vertices[i].co for i, d in enumerate(DONO) if d.startswith(pref)]
    MESH.evaluated_get(dg).to_mesh_clear(); return out
def folga_seg(pref):
    ds = [dist_feixe_local(p) for p in malha_mao("Left", pref)]
    return min(d for d, _ in ds), sum(1 for _, i in ds if i)
# palma/base fora do feixe: afasta a mão se algo da mão já entra com os dedos abertos
REFINO = []
def girar(pb, dx=0.0, dz=0.0):
    e = pb.rotation_euler; pb.rotation_euler = (e[0] + math.radians(dx), e[1], e[2] + math.radians(dz)); upd()
def dentro_dedo(d, ks=(1, 2, 3)):
    return sum(folga_seg(f"LeftHand{d}{k}")[1] for k in ks)
# polegar: abre pela base (flexão e abdução) até nenhum vértice do polegar entrar no feixe; juntas nunca abaixo de 0°
t1, t2, t3 = (G.pose.bones[f"LeftHandThumb{k}"] for k in (1, 2, 3))
for pb in (t1, t2, t3): pb.rotation_mode = 'XYZ'
for pb in (t2, t3):
    if pb.rotation_euler[0] < 0: pb.rotation_euler = (0.0, pb.rotation_euler[1], pb.rotation_euler[2])
upd(); passos = 0
while dentro_dedo("Thumb") and passos < 40:
    girar(t1, dx=-2.0, dz=1.0); passos += 1
for d in ("Index", "Middle", "Ring", "Pinky"):
    pbs = [G.pose.bones[f"LeftHand{d}{k}"] for k in (1, 2, 3)]
    for pb in pbs:
        pb.rotation_mode = 'XYZ'
        if pb.rotation_euler[0] < 0: pb.rotation_euler = (0.0, pb.rotation_euler[1], pb.rotation_euler[2])
    upd()
    for k in (3, 2, 1):                                      # entrou: abre da ponta para a base, nunca abaixo de 0°
        pb = pbs[k - 1]; passos = 0
        while folga_seg(f"LeftHand{d}{k}")[1] + (folga_seg(f"LeftHand{d}{k+1}")[1] if k < 3 else 0) and pb.rotation_euler[0] > 0 and passos < 30:
            girar(pb, dx=-2.0); passos += 1
    for k in (2, 3):                                         # longe: fecha 2° até encostar (≤2 mm) sem entrar
        pb = pbs[k - 1]; m, dentro = folga_seg(f"LeftHand{d}{k}"); passos = 0
        while m > 0.002 and not dentro and passos < 25:
            e = tuple(pb.rotation_euler); girar(pb, dx=2.0); m2, dentro2 = folga_seg(f"LeftHand{d}{k}"); passos += 1
            if dentro2 or m2 > m + 0.0005 or pb.rotation_euler[0] > math.radians(100):
                pb.rotation_euler = e; upd(); break
            m = m2
for d in ("Index", "Middle", "Ring", "Pinky", "Thumb"):
    for k in (1, 2, 3):
        m, n = folga_seg(f"LeftHand{d}{k}")
        REFINO.append((f"{d}{k}", round(math.degrees(G.pose.bones[f"LeftHand{d}{k}"].rotation_euler[0])), round(m * 1000, 1), n))
print("dedos esq. (osso, ângulo, folga mm):", REFINO)
print("palma dentro do feixe:", folga_seg("LeftHandBind"))
DEDOS_E = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"LeftHand{d}{k}" for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}

# pinça da direita: busca na MALHA (polegar e indicador encostando no fio, sem fechar um dentro do outro)
def verts_de(prefixos):
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); Wmx = MESH.matrix_world
    out = {p: [] for p in prefixos}
    for i, v in enumerate(me.vertices):
        d = DONO[i]
        for p in prefixos:
            if d.startswith(p): out[p].append(Wmx @ v.co)
    MESH.evaluated_get(dg).to_mesh_clear(); return out

corpo(0); colocar_esq(0, TH_E, GI_E); colocar_dir(0, PH_D, GI_D)
melhor_p = None
for t1x in range(10, 56, 5):
    for t1z in (0, 10, 20, 30):
        for ic in (15, 22, 30, 38):
            dedos_pinca_dir(t1x, t1z, ic)
            a = G.matrix_world @ G.pose.bones["RightHandThumb3"].tail; b = G.matrix_world @ G.pose.bones["RightHandIndex3"].tail
            gap = (a - b).length
            nota = abs(gap - 0.013)
            if melhor_p is None or nota < melhor_p[0]: melhor_p = (nota, t1x, t1z, ic, gap)
print("pinça (ossos): ", melhor_p)
PINCA = melhor_p[1:4]
dedos_pinca_dir(*PINCA)
vv = verts_de(["RightHandThumb3", "RightHandIndex3"])
gap_malha = min((p - q).length for p in vv["RightHandThumb3"][::3] for q in vv["RightHandIndex3"][::3])
print("pinça: menor distância polegar×indicador na malha = %.1f mm" % (gap_malha * 1000))

# ponto da pinça medido na malha: meio do par polegar/indicador mais próximo -> offset no espaço da mão
def ponto_pinca_malha():
    vv = verts_de(["RightHandThumb3", "RightHandIndex3"])
    best = None
    for p in vv["RightHandThumb3"]:
        for q in vv["RightHandIndex3"][::2]:
            d = (p - q).length
            if best is None or d < best[0]: best = (d, p, q)
    return (best[1] + best[2]) * 0.5, best[0]
pm, _ = ponto_pinca_malha()
Mh = Wm("RightHand"); OFF_P = Mh.to_3x3().normalized().inverted() @ (pm - Mh.translation)
print("offset da pinça no espaço da mão:", tuple(round(x, 4) for x in OFF_P))

# ---------------------------------------------------------------- linha esticada (feixe -> pinça -> pontinha solta)
lin = bpy.data.objects.get("amarracao_linha_esticada")
if lin:
    cu_old = lin.data; bpy.data.objects.remove(lin, do_unlink=True)
    if cu_old.users == 0: bpy.data.curves.remove(cu_old)
NPL = 40
lin = curva_obj("amarracao_linha_esticada", [[(0, 0, 0)] * NPL], [False])

def pontos_linha(s, t):
    pts = []
    n1 = 30
    for k in range(n1):                                     # trecho esticado: reto (a mão puxa), 0,5 mm de barriga
        u = k / (n1 - 1); p = s.lerp(t, u) - U * 0.0005 * math.sin(math.pi * u); pts.append(p)
    d = (t - s).normalized()
    for k in range(1, NPL - n1 + 1):                        # pontinha que sobra depois dos dedos, caindo
        u = k / (NPL - n1); pts.append(t + d * 0.012 * u - U * 0.022 * u * u)
    return pts

# ---------------------------------------------------------------- quadros
NOME = "segurar_amarracao"
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for o in (feixe, lin): o.animation_data_clear()
if lin.data.animation_data: lin.data.animation_data_clear()
LOG = []; TW = {}
for fr in range(N):
    corpo(fr)
    feixe.matrix_world = feixe_matriz(fr)
    eE = colocar_esq(fr, TH_E, GI_E)
    for n, e in DEDOS_E.items():
        pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
    upd()
    twE = repartir_torcao("Left")
    eD, Rm, t = colocar_dir(fr, PH_D, GI_D, OFF_P)
    dedos_pinca_dir(*PINCA)
    twD = repartir_torcao("Right")
    s = feixe_matriz(fr) @ PONTA_LOCAL
    ptsl = pontos_linha(s, (G.matrix_world @ G.pose.bones["RightHand"].matrix) @ OFF_P)
    for p, v in zip(lin.data.splines[0].points, ptsl):
        p.co = (*v, 1); p.keyframe_insert("co", frame=fr)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
    feixe.keyframe_insert("location", frame=fr); feixe.keyframe_insert("rotation_euler", frame=fr)
    TW["Left"] = max(TW.get("Left", 0), abs(twE)); TW["Right"] = max(TW.get("Right", 0), abs(twD))
    if fr % 15 == 0: LOG.append(f"q{fr:2d} erroIK E {eE*1000:.1f} mm  D {eD*1000:.1f} mm  torção mão×antebraço E {twE:.0f}° D {twD:.0f}°")
for o in (feixe,):
    if o.animation_data and o.animation_data.action: o.animation_data.action.name = "amarracao_feixe_segurar"; o.animation_data.action.use_fake_user = True
if lin.data.animation_data and lin.data.animation_data.action:
    lin.data.animation_data.action.name = "amarracao_linha_segurar"; lin.data.animation_data.action.use_fake_user = True
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = 30
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/loja/poses/amarracao"
json.dump(dict(acao=NOME, beta=BETA, fwd_d=FWD_D, x_dir=X_DIR, x_esq=X_ESQ, raio=RAIO, theta_e=TH_E, giro_e=GI_E, phi_d=PH_D, giro_d=GI_D, pinca=PINCA, off_pinca=list(OFF_P),
               dedos_e=DEDOS_E), open(AQUI + "/parametros.json", "w"), indent=1)
print("\n".join(LOG)); print("torção total mão×antebraço (repartida ¼ ½ ¾):", {k: round(v) for k, v in TW.items()})
