# 2B-reu-animacao (11/11/2026) — ajudantes da animação do RÉU (jogador tira o réu do bolso, gira, arremessa no fio e puxa).
# Mesmo pipeline das animações aprovadas do avatar do jogador (segurar_foto_cima 05/11, girar_carretel 29/10):
# esqueleto "Genies" + malha do jogo "AvatarJogo_*"; IK de 2 ossos (fonte subir_escada_mao aprovada), quadro da mão,
# giro da mão repartido nos ossos *ForeArmTwist*Bind (¼ ½ ¾, base_luta aprovada), pés planos no chão (calcanhar sobe só
# se o tornozelo passar de 17°). Rodar DENTRO do Blender visível (MCP), nunca -b.
import bpy, math, json, os
from mathutils import Vector, Matrix, Quaternion, Euler
from mathutils.bvhtree import BVHTree
REU = "D:/Pipa Verse/Pipa-Verse/tools/reu"
sc = bpy.context.scene
G = bpy.data.objects["Genies"]
U = Vector((0, 0, 1))
def upd(): bpy.context.view_layer.update()
def Wm(b): return G.matrix_world @ G.pose.bones[b].matrix
def P(b): return Wm(b).translation.copy()
def T(b): return G.matrix_world @ G.pose.bones[b].tail
def setW(b, M): G.pose.bones[b].matrix = G.matrix_world.inverted() @ M; upd()
def rotW(b, q):
    M = Wm(b); p = M.translation.copy(); setW(b, Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p) @ M)
def ik2(a, b, c, alvo, polo, suave=None):
    A, B, C = P(a), P(b), P(c); la = (B - A).length; lb = (C - B).length
    d = alvo - A; n = d.normalized()
    if suave is None: suave = a.endswith("Arm")          # braços: nunca travam esticados (o cotovelo não gira de repente)
    if suave:
        Lt = la + lb; r0 = 0.88 * Lt; r1 = 0.975 * Lt; dd = d.length
        dist = dd if dd <= r0 else r0 + (r1 - r0) * math.tanh((dd - r0) / (r1 - r0))
    else: dist = min(d.length, (la + lb) * 0.999)
    ca = max(-1, min(1, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    rotW(a, (B - A).rotation_difference(n * la * ca + pp * la * sa)); B, C = P(b), P(c); rotW(b, (C - B).rotation_difference(A + n * dist - B))
    return (P(c) - alvo).length
def lerp(a, b, x): return a + (b - a) * x
def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
def cl(x, a=0.0, b=1.0): return max(a, min(b, x))

# ---- curvas suaves no tempo (PCHIP: passa pelas chaves, sem ultrapassar = sem tremor nem vaivém)
def _pchip(xs, ys, x):
    n = len(xs)
    if x <= xs[0]: return ys[0]
    if x >= xs[-1]: return ys[-1]
    h = [xs[i + 1] - xs[i] for i in range(n - 1)]; d = [(ys[i + 1] - ys[i]) / h[i] for i in range(n - 1)]
    m = [0.0] * n
    m[0] = d[0] if n == 2 else 0.0; m[-1] = d[-1] if n == 2 else 0.0
    for i in range(1, n - 1):
        if d[i - 1] * d[i] <= 0: m[i] = 0.0
        else:
            w1 = 2 * h[i] + h[i - 1]; w2 = h[i] + 2 * h[i - 1]; m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    i = max(k for k in range(n - 1) if xs[k] <= x); t = (x - xs[i]) / h[i]
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * ys[i] + (t3 - 2 * t2 + t) * h[i] * m[i] + (-2 * t3 + 3 * t2) * ys[i + 1] + (t3 - t2) * h[i] * m[i + 1]
def canal(chaves, x):
    """chaves = [(quadro, valor)] com valor escalar, tupla ou Vector"""
    xs = [k[0] for k in chaves]; v0 = chaves[0][1]
    if isinstance(v0, (int, float)): return _pchip(xs, [k[1] for k in chaves], x)
    r = [_pchip(xs, [k[1][j] for k in chaves], x) for j in range(len(v0))]
    return Vector(r) if isinstance(v0, Vector) else tuple(r)
def canal_ciclo(chaves, x, periodo):
    """canal periódico: as chaves de 0..periodo com valor(0) == valor(periodo); repete fora do intervalo (laço sem emenda)"""
    x = x % periodo
    ext = [(k[0] - periodo, k[1]) for k in chaves[-3:-1]] + chaves + [(k[0] + periodo, k[1]) for k in chaves[1:3]]
    return canal(ext, x)

# ---- repouso e medidas (ação desligada, pose zerada)
G.animation_data_create()
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
O = G.matrix_world.translation.copy(); O.z = 0.0
F = (P("LeftToeBase") - P("LeftFoot")); F.z = 0; F.normalize()
L = (P("LeftUpLeg") - P("RightUpLeg")); L.z = 0; L.normalize()
R_ = -L
EIXO = F.cross(U).normalized()                     # eixo lateral: rotW(b, Quaternion(EIXO, -a)) inclina para a frente
RF = {l: Wm(l + "Foot").to_3x3().normalized() for l in ("Left", "Right")}
H_ANK = P("LeftFoot").z - O.z; D_BOLA = (P("LeftToeBase") - P("LeftFoot")).dot(F)
ANK_DA_BOLA = -F * D_BOLA + U * (H_ANK - 0.014)
HIPS0 = P("Hips"); M_HIPS0 = Wm("Hips").copy()
HEAD_R0 = Wm("Head").to_3x3().normalized()
NECK_R0 = Wm("Neck").to_3x3().normalized()
def fora_de(l): return L if l == "Left" else R_
def olhos(): return P("Head") + U * 0.075 + F * 0.085   # aproximado, girado abaixo
def olhos_mundo():
    Rh = Wm("Head").to_3x3().normalized() @ HEAD_R0.inverted()
    return P("Head") + Rh @ (U * 0.075 + F * 0.085)
def tornozelo_pitch(b, p): return b + Quaternion(EIXO, math.radians(-p)) @ ANK_DA_BOLA
def _ang0():
    c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0

# ---- mão: eixo dos dedos (Y do osso) e lado da palma medidos no repouso (fonte aprovada da escada)
PALMA = {}
for l in ("Left", "Right"):
    Mh0 = Wm(l + "Hand"); inv = Mh0.inverted()
    pb = G.pose.bones[l + "HandMiddle1"]
    ponta0 = inv @ (G.matrix_world @ G.pose.bones[l + "HandMiddle3"].tail)
    pb.matrix_basis = Euler((0.7, 0, 0)).to_matrix().to_4x4(); upd()
    ponta1 = inv @ (G.matrix_world @ G.pose.bones[l + "HandMiddle3"].tail)
    pb.matrix_basis.identity(); upd()
    d = (ponta1 - ponta0); d.y = 0.0; PALMA[l] = d.normalized()
def quadro_mao(l, y_t, p_t):
    """rotação (mundo) da mão com os dedos para y_t e a palma para p_t"""
    yl = Vector((0, 1, 0)); pl = PALMA[l]
    y_t = y_t.normalized(); pt = (p_t - y_t * p_t.dot(y_t)).normalized()
    Bl = Matrix((yl, pl, yl.cross(pl))).transposed(); Bt = Matrix((y_t, pt, y_t.cross(pt))).transposed()
    return Bt @ Bl.inverted()
R0_FH = {l: G.data.bones[l + "ForeArm"].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[l + "Hand"].matrix_local.to_3x3().normalized() for l in ("Left", "Right")}

def zerar():
    for pb in G.pose.bones:
        pb.rotation_mode = 'QUATERNION'; pb.matrix_basis.identity()
    upd()

def repartir_torcao(l):
    """giro da mão em volta do antebraço (relativo ao repouso) vai para os ossos Twist: ¼ ½ ¾ (cada junta ≤ 36°)"""
    for k in (1, 2, 3):
        b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
        if b: b.matrix_basis.identity()
    upd()
    Rf = Wm(l + "ForeArm").to_3x3().normalized(); qd = (R0_FH[l].inverted() @ Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
    tw = 2 * math.atan2(qd.y, qd.w)
    if tw > math.pi: tw -= 2 * math.pi
    if tw < -math.pi: tw += 2 * math.pi
    eixo_a = (P(l + "Hand") - P(l + "ForeArm")).normalized(); Mh = Wm(l + "Hand")
    for k, f in ((1, 0.25), (2, 0.5), (3, 0.75)):
        b_ = f"{l}ForeArmTwist{k}Bind"
        if b_ in G.pose.bones: rotW(b_, Quaternion(eixo_a, tw * f))
    setW(l + "Hand", Mh)
    return math.degrees(tw)

def zerar_braco(l):
    """braço volta ao repouso antes do IK: o giro do braço não depende do que foi calculado antes (sem salto de quadro)"""
    for n in (l + "Arm", l + "ForeArm", l + "Hand", l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"):
        b = G.pose.bones.get(n)
        if b: b.matrix_basis.identity()
    upd()
def mao_em(l, pos, Rm, polo):
    """punho (cabeça do osso Hand) em pos com rotação Rm (3x3 mundo); cotovelo pelo polo; torção repartida"""
    zerar_braco(l)
    ik2(l + "Arm", l + "ForeArm", l + "Hand", pos, polo)
    Mh = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh.to_scale().to_4d()))
    return repartir_torcao(l)

def dedo_rot(l, nome, euler_graus):
    pb = G.pose.bones[f"{l}Hand{nome}"]
    pb.matrix_basis = Euler(tuple(math.radians(v) for v in euler_graus)).to_matrix().to_4x4()

def dedos(l, D):
    """D = {"Index": (a1,a2,a3), "Middle":…, "Ring":…, "Pinky":…, "Thumb": ((x,y,z),(x,y,z),(x,y,z))} em graus"""
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, a in zip((1, 2, 3), D[d]):
            e = a if isinstance(a, (tuple, list)) else (a, 0, 0)
            dedo_rot(l, f"{d}{k}", e)
    for k, e in zip((1, 2, 3), D["Thumb"]): dedo_rot(l, f"Thumb{k}", e)
    upd()
def mistura_dedos(A, B, w):
    r = {}
    for d in ("Index", "Middle", "Ring", "Pinky"): r[d] = tuple(a + (b - a) * w for a, b in zip(A[d], B[d]))
    r["Thumb"] = tuple(tuple(a + (b - a) * w for a, b in zip(ea, eb)) for ea, eb in zip(A["Thumb"], B["Thumb"]))
    return r

# ---- corpo: quadril, coluna, ombros, pernas com os pés planos no chão, olhar
PE = {}
LAT_PE = 0.095
def base_pes(df_l=0.03, df_r=-0.04, lat=LAT_PE):
    PE["Left"] = O + F * (D_BOLA + df_l) + L * lat + U * 0.014
    PE["Right"] = O + F * (D_BOLA + df_r) - L * lat + U * 0.014
base_pes()
INFO_PE = {}
def pernas():
    for l in ("Left", "Right"):
        fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.10
        b = PE[l]; p = 0.0; a = tornozelo_pitch(b, p)
        for _ in range(45):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if tz_de(l, p) <= 17.0 or p >= 44: break
            p += 0.5; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if p > 0.5: rotW(l + "ToeBase", Quaternion(EIXO, math.radians(p)))
        INFO_PE[l] = p

def corpo(X):
    """X: hip (Vector desloc. do quadril, mundo), hyaw (giro do quadril, + = para a esquerda), hpitch (+ = bacia p/ frente),
    sp (flexão da coluna, + = frente), syaw (giro do tronco), slat (+ = inclina para a esquerda), clav {l: (eleva, protrai)}"""
    zerar()
    M = M_HIPS0.copy(); M.translation = HIPS0 + X.get("hip", Vector()); setW("Hips", M)
    if X.get("hyaw"): rotW("Hips", Quaternion(U, math.radians(X["hyaw"])))
    if X.get("hpitch"): rotW("Hips", Quaternion(EIXO, math.radians(-X["hpitch"])))
    for b, k in (("Spine", 0.35), ("Spine1", 0.35), ("Spine2", 0.30)):
        if X.get("sp"): rotW(b, Quaternion(EIXO, math.radians(-X["sp"] * k)))
        if X.get("slat"): rotW(b, Quaternion(F, math.radians(-X["slat"] * k)))
        if X.get("syaw"): rotW(b, Quaternion(U, math.radians(X["syaw"] * k)))
    for l, (ele, pro) in X.get("clav", {}).items():
        s = 1 if l == "Left" else -1
        if ele: rotW(l + "Shoulder", Quaternion(F, math.radians(-ele * s)))       # ombro sobe (elevação da escápula)
        if pro: rotW(l + "Shoulder", Quaternion(U, math.radians(pro * s)))        # ombro para a frente (protração)
    pernas()

def olhar(alvo, peso=1.0):
    """pescoço (40%) e cabeça (60%) viram para o alvo; giro sem rolar a cabeça (yaw em volta do U do peito, pitch lateral)"""
    if peso <= 0: return
    for b, k in (("Neck", 0.4), ("Head", 1.0)):
        e = olhos_mundo(); v = (alvo - e).normalized()
        Rh = Wm("Head").to_3x3().normalized() @ HEAD_R0.inverted()
        frente = Rh @ F; up_h = Rh @ U
        # yaw em volta do "para cima" da cabeça e pitch em volta do lado da cabeça
        def plano(x, n): x = x - n * x.dot(n); return x.normalized() if x.length > 1e-6 else x
        a1 = plano(frente, up_h); a2 = plano(v, up_h)
        yaw = math.atan2(a1.cross(a2).dot(up_h), a1.dot(a2))
        q1 = Quaternion(up_h, yaw * k * peso)
        frente2 = q1 @ frente; lado = (q1 @ (Rh @ EIXO)).normalized()
        b1 = plano(frente2, lado); b2 = plano(v, lado)
        pit = math.atan2(b1.cross(b2).dot(lado), b1.dot(b2))
        q2 = Quaternion(lado, pit * k * peso)
        rotW(b, q2 @ q1)

# ---- malha do jogo (visível): pele do corpo, cabeça, roupas; quem é dono de cada vértice
AV = [o for o in bpy.data.objects if o.name.startswith("AvatarJogo_") and o.type == 'MESH' and not o.hide_viewport]
def _dono(o):
    g = {vg.index: vg.name for vg in o.vertex_groups}
    return [g[max(v.groups, key=lambda x: x.weight).group].replace("Bind", "") if v.groups else "" for v in o.data.vertices]
DONO = {o.name: _dono(o) for o in AV}
MODO = ["ver"]
def modo(m):
    """'rapido' = todos os modificadores da malha desligados (só o esqueleto avalia: ~6 ms por atualização);
    'medir' = só o Armature (índices = malha base); 'ver' = tudo ligado (como o Eduardo vê)"""
    for o in AV:
        for md in o.modifiers:
            if m == "ver": md.show_viewport = True
            elif m == "medir": md.show_viewport = (md.type == 'ARMATURE')
            else: md.show_viewport = False
    MODO[0] = m
_PILHA = []
def mods_medida(ligar):
    """WELD/SUBSURF mudam a topologia: durante a medição só o Armature fica ligado; depois volta ao modo anterior"""
    if not ligar: _PILHA.append(MODO[0]); modo("medir")
    else: modo(_PILHA.pop() if _PILHA else "ver")
def malha_av():
    """{nome: ([pos mundo], [polígonos])} na pose atual (com mods_medida(False) os índices batem com DONO)"""
    dg = bpy.context.evaluated_depsgraph_get(); out = {}
    for o in AV:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world
        out[o.name] = ([M @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]); ev.to_mesh_clear()
    return out
def mao_bvh(l, mav=None, prefixo=None):
    """BVH só da pele da mão l (dedos + palma), na pose atual"""
    mav = mav or malha_av(); vs_all = []; ps_all = []
    pre = prefixo or (l + "Hand",)
    for o in AV:
        vs, ps = mav[o.name]; dn = DONO[o.name]; base = len(vs_all)
        sel = [p for p in ps if all(dn[i].startswith(pre) for i in p)]
        if not sel: continue
        idx = sorted({i for p in sel for i in p}); m = {i: k for k, i in enumerate(idx)}
        vs_all += [vs[i] for i in idx]; ps_all += [tuple(base + m[i] for i in p) for p in sel]
    return BVHTree.FromPolygons(vs_all, ps_all) if ps_all else None, vs_all
