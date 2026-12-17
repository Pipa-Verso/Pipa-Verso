# T04 (26/11/2026): conferência da pose da PRIMEIRA PESSOA empinando (MaosPipaPrimeiraPessoa.cs) no esqueleto Genies do jogador.
# Reproduz em Python a MESMA conta do C# (mesmos parâmetros padrão do AjustesPipaJogador), sobre a pose aprovada
# empinar_lados_APROVADA / recolher_pipa_APROVADA (pipa_genies.blend), e mede:
#   - Biomecanica (tools/animacao/biomecanica.py): cotovelo, punho, punho_lat, ombro, todas as juntas;
#   - torção mão × antebraço (e a que a malha vê, mão × Twist3Bind) ≤ 36°;
#   - malha da mão esquerda × malha do Carretel_Novo.fbx (≤ 8 mm, 0 dentro); mão direita × carretel (recolher);
#   - malha do antebraço e da mão × malha do tronco (0 vértices dentro);
#   - fotos em zoom das juntas e a vista do jogador.
# Uso (Blender COM janela, fecha sozinho):  blender.exe pipa_genies.blend --python conferir_fp.py -- <modo_carretel> <rotulo>
#   modo_carretel = tela (código entregue: offset no espaço da câmera) | mao (correção: preso na mão esquerda)
import bpy, math, json, os, sys
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
import numpy as np

BASE = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t04_jogabilidade\conferencia"
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
MODO = args[0] if args else "tela"
ROT = args[1] if len(args) > 1 else MODO
FOTOS = "fotos" in args
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())

# ---- parâmetros padrão do AjustesPipaJogador.cs (Unity: x direita, y cima, z frente)
AJ = dict(maoLinhaTela=(0.13, -0.12, 0.27), carretelTela=(-0.16, -0.22, 0.26), puxadaMao=0.09, darLinhaMao=0.05, ladoMao=0.10,
          maoSegueLinha=0.35, elevacaoMaxMao=55.0, alturaPipaNaTela=0.6, pitchMinimo=-0.08, recuoOlho=0.07,
          carretelNaMao=(0.07, 0.01, 0.02), giroCarretelTela=(0.0, 30.0, 0.0),
          folgaCarretelMao=float(os.environ.get("T04_FOLGA", "0.049")), pitchMaosMax=30.0, giroMaoForaDaFace=0.07, folgaMaoCarretel=0.12, folgaAntebracoCarretel=0.07)
if os.environ.get("T04_AJ"): AJ.update({k: (tuple(v) if isinstance(v, list) else v) for k, v in json.loads(os.environ["T04_AJ"]).items()})
COT_MIN, COT_MAX, PUNHO_FLEX, PUNHO_DESVIO, FOLGA_PEITO = 5.0, 140.0, 70.0, 25.0, 0.22
FOV = 60.0
OLHO_CIMA, OLHO_FRENTE = 0.075, 0.11

arm = bpy.data.objects["Genies"]; body = bpy.data.objects["Default"]; face = bpy.data.objects.get("unified-face")
W = arm.matrix_world.copy(); Wi = W.inverted(); P = arm.pose.bones
manter = {arm.name, body.name, face.name if face else ""}
for o in bpy.data.objects:
    if o.name not in manter:
        o.hide_viewport = True; o.hide_render = True
def upd(): bpy.context.view_layer.update()

# ---- repouso (ação desligada, pose zerada): Biomecanica e medidas de repouso
ad = arm.animation_data
ad.action = None
for pb in P: pb.matrix_basis = Matrix.Identity(4)
upd()
bio = Biomecanica(arm)
FWD, RIGHT, UP = bio.ax0
def pos(b): return W @ P[b].head
def rot(b): return (W @ P[b].matrix).to_quaternion()
def set_rot(b, q):
    M = W @ P[b].matrix
    P[b].matrix = Wi @ Matrix.LocRotScale(M.to_translation(), q, M.to_scale()); upd()
REL0 = {l: rot(l + "ForeArm").inverted() @ rot(l + "Hand") for l in ("Right", "Left")}
REL0T = {l: rot(l + "ForeArm").inverted() @ rot(l + "ForeArmTwist3Bind") for l in ("Right", "Left")}

# grupos dominantes de cada vértice (o modificador de armadura não muda a topologia)
nomes = {g.index: g.name for g in body.vertex_groups}
dom = []
for v in body.data.vertices:
    best, bw = None, 0.0
    for g in v.groups:
        if g.weight > bw: best, bw = nomes[g.group], g.weight
    dom.append(best or "")
def idx(pref): return [i for i, n in enumerate(dom) if any(n.startswith(p) for p in pref)]
MAO = {l: idx([l + "Hand"]) for l in ("Right", "Left")}
ANTE = {l: idx([l + "ForeArm"]) for l in ("Right", "Left")}
TRONCO_G = ("HipsBind", "SpineBind", "Spine1Bind", "Spine2Bind", "NeckBind")
tronco_set = set(idx(TRONCO_G))
polys_tronco = [list(p.vertices) for p in body.data.polygons if all(i in tronco_set for i in p.vertices)]

# Mao.Medir(raiz, "LeftHand") do C#: vértices com peso ≥ 0,5 no LeftHandBind, no espaço do osso (repouso); centro e eixos (PCA)
def medir_mao(lado):
    osso = lado + "HandBind"; gi = body.vertex_groups[osso].index
    Mb = (W @ P[osso].bone.matrix_local).inverted() @ body.matrix_world
    pts = []
    for v in body.data.vertices:
        for g in v.groups:
            if g.group == gi and g.weight >= 0.5: pts.append(Mb @ v.co)
    A = np.array([[p.x, p.y, p.z] for p in pts]); c = A.mean(0); C = np.cov((A - c).T)
    w, V = np.linalg.eigh(C); o = np.argsort(w)[::-1]
    v1, v2, v3 = (Vector(V[:, k]) for k in o)
    if v1.dot(Vector(c)) < 0: v1 = -v1
    return Vector(c), v1, v2, v3, len(pts)
MAO_E = medir_mao("Left")

# carretel novo
bpy.ops.import_scene.fbx(filepath=r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\modelos\novo\Resources\Pipa\Carretel_Novo.fbx")
car = [o for o in bpy.context.selected_objects if o.type == 'MESH'][0]
for o in bpy.context.selected_objects:
    if o is not car: o.hide_viewport = True
car.parent = None
cv = [v.co.copy() for v in car.data.vertices]
xs = [v.x for v in cv]; RAIO_X = (min(xs), max(xs))
R_car = max(math.hypot(v.y, v.z) for v in cv)
MEIA = max(abs(RAIO_X[0]), abs(RAIO_X[1]))   # face mais longe do centro no eixo (o C# usa a maior)
car_polys = [list(p.vertices) for p in car.data.polygons]

def colocar_carretel(centro, eixoX, cima):
    x = eixoX.normalized(); y = (cima - x * cima.dot(x)).normalized(); z = x.cross(y)
    car.matrix_world = Matrix(((x.x, y.x, z.x, centro.x), (x.y, y.y, z.y, centro.y), (x.z, y.z, z.z, centro.z), (0, 0, 0, 1)))
    upd()
    vw = [car.matrix_world @ v for v in cv]
    return BVHTree.FromPolygons(vw, car_polys)

def verts_corpo():
    dg = bpy.context.evaluated_depsgraph_get(); be = body.evaluated_get(dg); me = be.to_mesh()
    vw = [body.matrix_world @ v.co for v in me.vertices]; be.to_mesh_clear(); return vw

def dentro(bvh, pts, raio):
    n, dmin = 0, 1e9
    for p in pts:
        r = bvh.find_nearest(p, raio)
        if r[0] is None: continue
        q, nrm, _, d = r
        s = (p - q).dot(nrm)
        if s < -0.0005: n += 1; dmin = min(dmin, -d)
        else: dmin = min(dmin, d)
    return n, dmin

# ---- a conta do C#
def look(f, u):
    z = f.normalized(); x = u.cross(z).normalized(); y = z.cross(x)
    return Matrix((x, y, z)).transposed().to_quaternion()
def proj(v, n): return v - n * v.dot(n)
def signed(a, b, ax):
    ang = math.degrees(a.angle(b)) if a.length > 1e-9 and b.length > 1e-9 else 0.0
    return ang if ax.dot(a.cross(b)) >= 0 else -ang
def limitar_punho(lado):
    ante, mao, med, ind, mind = (lado + n for n in ("ForeArm", "Hand", "HandMiddle1", "HandIndex1", "HandPinky1"))
    F = (pos(mao) - pos(ante)).normalized(); H = (pos(med) - pos(mao)).normalized(); K = (pos(ind) - pos(mind)).normalized()
    R = proj(K, F).normalized(); Pn = F.cross(R)
    hF, hR, hP = H.dot(F), H.dot(R), H.dot(Pn)
    dv = math.degrees(math.atan2(hR, math.hypot(hF, hP))); fl = math.degrees(math.atan2(hP, hF))
    d2 = max(-PUNHO_DESVIO, min(PUNHO_DESVIO, dv)); f2 = max(-PUNHO_FLEX, min(PUNHO_FLEX, fl))
    if abs(d2 - dv) < 0.01 and abs(f2 - fl) < 0.01: return
    dr, fr = math.radians(d2), math.radians(f2)
    H2 = (F * math.cos(fr) + Pn * math.sin(fr)) * math.cos(dr) + R * math.sin(dr)
    inv = rot(mao).inverted(); hL = inv @ H; kL = inv @ K
    c0 = hL.dot(kL); al = math.sin(dr); be = math.cos(dr) * math.cos(fr); m = math.hypot(al, be)
    psi = math.atan2(be, al); acc = math.acos(max(-1, min(1, c0 / m)))
    phi = psi + acc if math.cos(psi + acc) >= math.cos(psi - acc) else psi - acc
    K2 = R * math.cos(phi) + F * math.sin(phi)
    set_rot(mao, look(H2, K2) @ look(hL, kL).inverted())

def braco(direito, alvo, dedos, frente, cu, cr):
    l = "Right" if direito else "Left"
    A, B, C, Mm = l + "Arm", l + "ForeArm", l + "Hand", l + "HandMiddle1"
    lado = 1.0 if direito else -1.0
    rC0 = rot(C)
    relAnte0 = rot(A).inverted() @ rot(B); relMao = rot(B).inverted() @ rot(C)
    S, E, Wp = pos(A), pos(B), pos(C)
    la, lb = (E - S).length, (Wp - E).length
    cima0, ante0 = E - S, Wp - E
    dob = cima0.cross(ante0)
    if dob.length < 1e-4: dob = cima0.cross(-frente * lado + Vector((0, 0, -0.01)))
    dobLocal = rot(A).inverted() @ dob.normalized()
    flex0 = math.degrees(cima0.angle(ante0))
    desloc = Vector()
    if direito:
        pd, pi, ind = pos("RightHandThumb3"), pos("RightHandThumb2"), pos("RightHandIndex1")
        desloc = rC0.inverted() @ (((pd + (pd - pi) * 0.8) + ind) * 0.5 - Wp)
    v = alvo - S; lv = v.length
    if math.degrees(math.asin(max(-1, min(1, v.dot(UP) / lv)))) > AJ["elevacaoMaxMao"]:
        hz = proj(v, UP).normalized(); e = math.radians(AJ["elevacaoMaxMao"])
        alvo = S + (hz * math.cos(e) + UP * math.sin(e)) * lv
    f = (alvo - pos("Spine2")).dot(frente)
    if f < FOLGA_PEITO: alvo = alvo + frente * (FOLGA_PEITO - f)
    alvoPunho = alvo - (rC0 @ desloc if direito else Vector())
    for it in range(2):
        d = (alvoPunho - S).length
        cosI = max(-1, min(1, (la * la + lb * lb - d * d) / (2 * la * lb)))
        flex = max(COT_MIN, min(COT_MAX, 180 - math.degrees(math.acos(cosI))))
        set_rot(B, Quaternion(rot(A) @ dobLocal, math.radians(flex - flex0)) @ (rot(A) @ relAnte0))
        set_rot(A, (pos(C) - S).rotation_difference(alvoPunho - S) @ rot(A))
        eixo = (alvoPunho - S).normalized()
        cP = proj(pos(B) - S, eixo); dP = proj((-cu * 0.8 + cr * (0.45 * lado)).normalized(), eixo)
        if cP.length > 1e-4 and dP.length > 1e-4: set_rot(A, Quaternion(eixo, math.radians(signed(cP, dP, eixo))) @ rot(A))
        mao = rot(B) @ relMao
        if dedos is not None:
            dAtual = mao @ (rot(C).inverted() @ (pos(Mm) - pos(C)))
            aj = dAtual.rotation_difference(dedos)
            if aj.angle > math.radians(35): aj = Quaternion(aj.axis, math.radians(35))
            mao = aj @ mao
        set_rot(C, mao)
        if direito: alvoPunho = alvo - rot(C) @ desloc
    limitar_punho(l)

def centro_carretel(cf, cu, cr):
    """Devolve (centro, eixoX, cima) do carretel pelo modo do código."""
    if MODO == "tela":
        h, m = pos("LeftHand"), pos("LeftHandMiddle1")
        cm = h.lerp(m, 0.6); o = AJ["carretelNaMao"]
        centro = cm + cr * o[0] + cu * o[1] + cf * o[2]
        a = math.radians(AJ["giroCarretelTela"][1])   # Unity Euler y: x' = (cos a, 0, -sin a) no espaço da câmera
        return centro, cr * math.cos(a) - cf * math.sin(a), cu
    # mao: Mao.Medir(LeftHand): centro da palma; eixo polegar–mindinho para o lado do polegar; face do carretel a folga do centro
    c, v1, v2, v3, _ = MAO_E
    Mp = W @ P["LeftHandBind"].matrix
    centro_m = Mp @ c; lat = (Mp.to_3x3() @ v2).normalized()
    if lat.dot(pos("LeftHandThumb1") - centro_m) < 0: lat = -lat
    return centro_m + lat * (MEIA + AJ["folgaCarretelMao"]), lat, cu

def fora_do_carretel(p, c, x, meia, raio, folga):
    d = p - c; a = d.dot(x); r = d - x * a; lr = r.length; A, R = meia + folga, raio + folga
    if abs(a) >= A or lr >= R: return p
    if R - lr <= A - abs(a):
        dr = r / lr if lr > 1e-5 else proj(UP, x).normalized()
        return c + x * a + dr * R
    return c + x * (A if a >= 0 else -A) + r

def dentro_fechado(bvh, pts):
    """Malha fechada (carretel): dentro = número ímpar de cruzamentos em DUAS direções; e a menor distância à superfície."""
    n, dmin = 0, 1e9
    dirs = (Vector((0.577, 0.577, 0.577)), Vector((-0.31, 0.83, -0.46)).normalized())
    for p in pts:
        par = []
        for dd in dirs:
            o = p.copy(); k = 0
            for _ in range(64):
                h = bvh.ray_cast(o, dd, 2.0)
                if h[0] is None: break
                k += 1; o = h[0] + dd * 1e-5
            par.append(k % 2 == 1)
        r = bvh.find_nearest(p, 2.0)
        d = r[3] if r[0] is not None else 1e9
        if all(par): n += 1; dmin = min(dmin, -d)
        else: dmin = min(dmin, d)
    return n, dmin

def caso(nome, acao, quadro, lado, puxando, soltando, recolhendo, elev, fase=0.0):
    ad.action = bpy.data.actions[acao]
    bpy.context.scene.frame_set(int(quadro), subframe=quadro - int(quadro)); upd()
    pre = bio.medir()
    def torc(l):
        D = (rot(l + "ForeArm").inverted() @ rot(l + "Hand")) @ REL0[l].inverted()
        tw = math.degrees(2 * math.atan2(Vector((D.x, D.y, D.z)).dot(Vector((0, 1, 0))), D.w)); return (tw + 180) % 360 - 180
    pre_tw = {l: torc(l) for l in ("Right", "Left")}
    olho0 = pos("Head") + UP * OLHO_CIMA + FWD * OLHO_FRENTE
    pipa = olho0 + (FWD * math.cos(math.radians(elev)) + UP * math.sin(math.radians(elev))) * 40.0
    dk = pipa - olho0
    pk = math.atan2(dk.dot(UP), proj(dk, UP).length)
    pitch = max(AJ["pitchMinimo"], min(1.45, pk - AJ["alturaPipaNaTela"] * math.radians(FOV / 2)))
    cf = FWD * math.cos(pitch) + UP * math.sin(pitch); cu = -FWD * math.sin(pitch) + UP * math.cos(pitch)
    cr = cf.cross(cu)
    if cr.dot(RIGHT) < 0: cr = -cr
    olho = olho0 - FWD * AJ["recuoOlho"]
    pm = min(pitch, math.radians(AJ["pitchMaosMax"]))   # as mãos se compõem numa câmera de no máximo pitchMaosMax
    cfm = FWD * math.cos(pm) + UP * math.sin(pm); cum = -FWD * math.sin(pm) + UP * math.cos(pm)
    def tela(v): return olho + cr * v[0] + cum * v[1] + cfm * v[2]
    # mão esquerda
    braco(False, tela(AJ["carretelTela"]), None, FWD, cum, cr)
    centro, eixo, cima = centro_carretel(cf, cu, cr)
    # mão direita
    t = AJ["maoLinhaTela"]; alvoD = tela((t[0] + lado * AJ["ladoMao"], t[1], t[2]))
    dkk = (pipa - alvoD).normalized()
    alvoD = alvoD + proj(dkk, cfm) * (AJ["maoSegueLinha"] * 0.12)
    if puxando: alvoD = alvoD + (-cfm * 0.55 - cum * 0.45).normalized() * AJ["puxadaMao"]
    if soltando: alvoD = alvoD + dkk * AJ["darLinhaMao"]
    if recolhendo:
        x = eixo.normalized(); u = x.cross(cf)
        if u.length < 1e-2: u = cu
        u.normalize(); vv = x.cross(u).normalized()
        off = 0.06 if MODO == "tela" else MEIA + AJ["giroMaoForaDaFace"]
        alvoD = centro + x * off + (u * math.cos(fase) + vv * math.sin(fase)) * (0.07 if MODO == "tela" else 0.06)
    if MODO == "mao":
        ex = eixo.normalized(); alvoD = fora_do_carretel(alvoD, centro, ex, MEIA, R_car, AJ["folgaMaoCarretel"])
        maior = Vector()
        for i in range(5, 11):
            q = pos("RightArm").lerp(alvoD, i / 10.0); dq = fora_do_carretel(q, centro, ex, MEIA, R_car, AJ["folgaAntebracoCarretel"]) - q
            if dq.length > maior.length: maior = dq
        alvoD = alvoD + maior
    braco(True, alvoD, (dkk * 0.6 + cu * 0.4).normalized(), FWD, cum, cr)
    if MODO == "mao":
        ex = eixo.normalized(); res_voltas = 0
        for volta in range(2):
            maior = Vector()
            for i in range(13):
                q = pos("RightForeArm").lerp(pos("RightHand"), i / 8.0) if i <= 8 else pos("RightHand").lerp(pos("RightHandMiddle1"), (i - 8) / 4.0)
                dq = fora_do_carretel(q, centro, ex, MEIA, R_car, AJ["folgaAntebracoCarretel"]) - q
                if dq.length > maior.length: maior = dq
            if maior.length < 1e-3: break
            alvoD = alvoD + maior * 1.2; res_voltas += 1
            braco(True, alvoD, (dkk * 0.6 + cu * 0.4).normalized(), FWD, cum, cr)
    med = bio.medir()
    res = {"caso": nome, "elev": elev, "pitch_cam": round(math.degrees(pitch), 1)}
    for l, L in (("Right", "D"), ("Left", "E")):
        res["cotovelo" + L] = round(med[l + "_cotovelo_flex"], 1); res["punho" + L] = round(med[l + "_punho"], 1)
        res["punho_lat" + L] = round(med[l + "_punho_lat"], 1); res["ombro_flex" + L] = round(med[l + "_ombro_flex"], 1)
        res["ombro_abd" + L] = round(med[l + "_ombro_abd"], 1)
        D = (rot(l + "ForeArm").inverted() @ rot(l + "Hand")) @ REL0[l].inverted()
        tw = math.degrees(2 * math.atan2(Vector((D.x, D.y, D.z)).dot(Vector((0, 1, 0))), D.w)); tw = (tw + 180) % 360 - 180
        D3 = (rot(l + "ForeArm").inverted() @ rot(l + "ForeArmTwist3Bind")) @ REL0T[l].inverted()
        t3 = math.degrees(2 * math.atan2(Vector((D3.x, D3.y, D3.z)).dot(Vector((0, 1, 0))), D3.w)); t3 = (t3 + 180) % 360 - 180
        res["torcao" + L] = round(tw, 1); res["torcao_malha" + L] = round((tw - t3 + 180) % 360 - 180, 1)
        res["torcao_clipe" + L] = round(pre_tw[l], 1); res["torcao_acrescida" + L] = round((tw - pre_tw[l] + 180) % 360 - 180, 1)
        S, E, Wp = pos(l + "Arm"), pos(l + "ForeArm"), pos(l + "Hand")
        res["braco_m" + L] = round((E - S).length + (Wp - E).length, 3)
        res["alcance" + L] = round((Wp - S).length / ((E - S).length + (Wp - E).length), 3)
    # pose aprovada antes da conta (referência)
    res["pre_cotD"] = round(pre["Right_cotovelo_flex"], 1); res["pre_punhoD"] = round(pre["Right_punho"], 1)
    fora = [x for x in bio.fora(med) if any(k in x[0] for k in ("ombro", "cotovelo", "punho"))]
    res["fora_bracos"] = fora; res["fora_todas"] = bio.fora(med)
    # malhas
    vw = verts_corpo()
    bvh_car = colocar_carretel(centro, eixo, cima)
    nE, dE = dentro_fechado(bvh_car, [vw[i] for i in MAO["Left"]])
    nD, dD = dentro_fechado(bvh_car, [vw[i] for i in MAO["Right"] + ANTE["Right"]])
    res["maoE_carretel_dentro"] = nE; res["maoE_carretel_mm"] = round(dE * 1000, 1)
    res["bracoD_carretel_dentro"] = nD; res["bracoD_carretel_mm"] = round(dD * 1000, 1)
    nE2, _ = dentro_fechado(bvh_car, [vw[i] for i in ANTE["Left"]]); res["anteE_carretel_dentro"] = nE2
    if MODO == "mao":
        # menor folga (mm) com 0 vértice da mão esquerda dentro do carretel, e o contato nela
        c_, v1_, v2_, v3_, _ = MAO_E
        Mp = W @ P["LeftHandBind"].matrix; cm = Mp @ c_; lat = (Mp.to_3x3() @ v2_).normalized()
        if lat.dot(pos("LeftHandThumb1") - cm) < 0: lat = -lat
        maoE = [vw[i] for i in MAO["Left"] + ANTE["Left"]]
        for fmm in range(0, 120, 1):
            b = colocar_carretel(cm + lat * (MEIA + fmm / 1000.0), lat, cima)
            n_, d_ = dentro_fechado(b, maoE)
            if n_ == 0: res["folga_min_mm"] = fmm; res["contato_na_folga_min_mm"] = round(d_ * 1000, 1); break
        colocar_carretel(centro, eixo, cima)
    bvh_t = BVHTree.FromPolygons(vw, polys_tronco)
    for l, L in (("Right", "D"), ("Left", "E")):
        n, d = dentro(bvh_t, [vw[i] for i in MAO[l] + ANTE[l]], 0.06)
        res["tronco_dentro" + L] = n; res["tronco_mm" + L] = round(d * 1000, 1) if d < 1e8 else None
    if FOTOS: fotos(nome, olho, cf, cu, cr)
    return res

# ---- fotos (viewport OpenGL pela câmera da cena)
cam_obj = None
def fotos(nome, olho, cf, cu, cr):
    global cam_obj
    sc = bpy.context.scene
    if cam_obj is None:
        cd = bpy.data.cameras.new("t04_cam"); cam_obj = bpy.data.objects.new("t04_cam", cd); sc.collection.objects.link(cam_obj)
    sc.camera = cam_obj
    win = bpy.context.window_manager.windows[0]
    area = next(a for a in win.screen.areas if a.type == 'VIEW_3D')
    reg = next(r for r in area.regions if r.type == 'WINDOW')
    area.spaces[0].shading.type = 'SOLID'; area.spaces[0].overlay.show_overlays = False
    def tirar(arq, origem, alvo, up, fov, rx, ry, perto=0.02):
        sc.render.resolution_x, sc.render.resolution_y = rx, ry
        z = (origem - alvo).normalized(); x = up.cross(z).normalized(); y = z.cross(x)
        cam_obj.matrix_world = Matrix(((x.x, y.x, z.x, origem.x), (x.y, y.y, z.y, origem.y), (x.z, y.z, z.z, origem.z), (0, 0, 0, 1)))
        cam_obj.data.sensor_fit = 'VERTICAL'; cam_obj.data.angle = math.radians(fov); cam_obj.data.clip_start = perto
        upd(); sc.render.filepath = os.path.join(BASE, arq)
        with bpy.context.temp_override(window=win, area=area, region=reg):
            bpy.ops.render.opengl(write_still=True, view_context=False)
    # vista do jogador: como no jogo, cabeça escondida (rosto fora) e plano próximo 0,08 m (CameraRig.nearPrimeiraPessoa)
    if face: face.hide_viewport = True
    tirar(f"{ROT}_{nome}_vista_jogador.png", olho, olho + cf, cu, FOV, 960, 540, 0.08)
    if face: face.hide_viewport = False
    for l, L in (("Right", "D"), ("Left", "E")):
        pu, co, om = pos(l + "Hand"), pos(l + "ForeArm"), pos(l + "Arm")
        n = (co - om).cross(pu - co)
        n = n.normalized() if n.length > 1e-4 else cr
        tirar(f"{ROT}_{nome}_cotovelo{L}.png", co + n * 0.45, co, UP, 40, 640, 640)
        hd = pos(l + "HandMiddle1") - pu; n2 = (pu - co).cross(hd)
        n2 = n2.normalized() if n2.length > 1e-4 else cr
        tirar(f"{ROT}_{nome}_punho{L}.png", pu + n2 * 0.30, pu + hd * 0.4, UP, 35, 640, 640)

CASOS = []
for elev, ne in ((45, "media"), (80, "alta"), (5, "baixa")):
    CASOS += [(f"neutro_{ne}", "empinar_lados_APROVADA", 15, 0, False, False, False, elev),
              (f"conduzir_direita_{ne}", "empinar_lados_APROVADA", 0, 1, False, False, False, elev),
              (f"conduzir_esquerda_{ne}", "empinar_lados_APROVADA", 30, -1, False, False, False, elev),
              (f"puxar_max_{ne}", "empinar_lados_APROVADA", 15, 0, True, False, False, elev),
              (f"dar_linha_max_{ne}", "empinar_lados_APROVADA", 15, 0, False, True, False, elev),
              (f"puxar_direita_{ne}", "empinar_lados_APROVADA", 0, 1, True, False, False, elev),
              (f"puxar_esquerda_{ne}", "empinar_lados_APROVADA", 30, -1, True, False, False, elev)]
for k in range(4):
    CASOS.append((f"recolher_fase{k * 90}", "recolher_pipa_APROVADA", k * 4.5, 0, False, False, True, 45, math.radians(k * 90)))
FOTO_CASOS = {"neutro_media", "conduzir_direita_media", "conduzir_esquerda_media", "puxar_max_media", "dar_linha_max_media",
              "neutro_alta", "neutro_baixa", "recolher_fase0", "recolher_fase180"}
saida = {"modo": MODO, "carretel": {"x_min": RAIO_X[0], "x_max": RAIO_X[1], "raio": R_car, "meia_largura": MEIA},
         "mao_esq_pca_vertices": MAO_E[4], "folga": AJ["folgaCarretelMao"], "casos": []}
for c in CASOS:
    fotos_antes = FOTOS
    FOTOS = fotos_antes and c[0] in FOTO_CASOS
    try: saida["casos"].append(caso(*c))
    except Exception as e:
        import traceback; saida["casos"].append({"caso": c[0], "erro": traceback.format_exc()})
    FOTOS = fotos_antes
json.dump(saida, open(os.path.join(BASE, f"resultado_{ROT}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1, default=str)
bpy.ops.wm.quit_blender()
