# 16/10/2026 — Prólogo: o jogador segura a fotografia com UMA mão, pela borda, entre a ponta do POLEGAR (na frente, lado da
# imagem) e a ponta do INDICADOR (atrás) — pedido do Eduardo. Olha para ela meio de longe; o outro braço fica relaxado.
# As pontas dos dois dedos são postas na borda por busca (posição do punho + giro da mão), com o pulso dentro da lei.
import bpy, bmesh, math, json, os
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
from mathutils import Vector, Matrix, Quaternion
exec(open(AQUI + "/segurar_foto.py", encoding="utf-8").read().split("foto = criar_foto()")[0])   # ajudantes, foto, olhos, contato (pose/colocar são trocados abaixo)
M_ = "Right"                     # mão que segura
DIST = 0.20; ABAIXO = 0.20; INCL = 20.0
CANTO = 0.008                    # pega o canto SUPERIOR direito, 8 mm para dentro das bordas: a foto fica pendurada abaixo da mão
FOLGA = 0.0035                   # meia espessura de cada ponta de dedo encostando no papel

LADO = 0.03                      # a foto fica um pouco para o lado da mão que segura (direita de quem olha)
def foto_matriz(fr):
    """referencial DIREITO da foto: +X = direita de quem olha, +Y = cima da imagem, +Z = frente da imagem (para o rosto)"""
    fase = 2 * math.pi * fr / N
    z = (-F * math.cos(math.radians(INCL)) + U * math.sin(math.radians(INCL))).normalized()   # a imagem olha para o rosto
    x = -L
    y = z.cross(x).normalized(); x = y.cross(z).normalized()
    R = Quaternion(z, math.radians(1.2) * math.sin(fase + 0.6)).to_matrix() @ Matrix((x, y, z)).transposed()
    M = R.to_4x4()
    M.translation = olhos() + F * DIST - U * (ABAIXO - 0.004 * math.sin(fase)) + x * LADO
    return M

def ponta(nome):
    pb = G.pose.bones[nome]; return G.matrix_world @ pb.tail

def dedos_pinca(l):
    for d, cv in (("Index", (22, 28, 14)), ("Middle", (55, 65, 40)), ("Ring", (62, 72, 45)), ("Pinky", (68, 75, 48))):
        for k, ang in zip((1, 2, 3), cv):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    for k, rot in ((1, (25, -10, 20)), (2, (15, 0, 0)), (3, (10, 0, 0))):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = tuple(math.radians(x) for x in rot)

def colocar(l, Mp, x):
    """x = (dx, dy, dz no referencial da foto, giro da mão em volta do eixo da pinça, inclinação dos dedos)"""
    Xk, Yk, Zk = eixos(Mp)
    E = Mp @ Vector((W / 2 - CANTO, H / 2 - CANTO, 0))
    alvo = E + Xk * x[0] + Yk * x[1] + Zk * x[2]
    sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * 0.25 - F * 0.05
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
    # dedos seguindo o antebraço (cotovelo → punho) até o canto, girados por x[4] em volta do vertical; palma girada por x[3]
    ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    dedos = (Quaternion(U, math.radians(x[4])) @ ante).normalized()
    base = U - dedos * U.dot(dedos)
    palma = Quaternion(dedos, math.radians(x[3])) @ (-base.normalized())
    palma = (palma - dedos * palma.dot(dedos)).normalized()
    Rm = quadro_mao(l, dedos, palma)
    Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    for _ in range(2):
        Rf = Wm(l + "ForeArm").to_3x3().normalized(); q = (Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
        tw = 2 * math.atan2(q.y, q.w); eixo_ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        rotW(l + "ForeArm", Quaternion(eixo_ante, tw))
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    dedos_pinca(l); upd()

def erro(l, Mp):
    Xk, Yk, Zk = eixos(Mp); E = Mp @ Vector((W / 2 - CANTO, H / 2 - CANTO, 0))
    pol = ponta(l + "HandThumb3"); ind = ponta(l + "HandIndex3")
    e = (pol - (E + Zk * FOLGA)).length + (ind - (E - Zk * FOLGA)).length    # polegar na FRENTE (lado da imagem), indicador atrás
    tw, dob = pulso(l)
    return e + max(0.0, dob - 45) * 0.004, e, dob

def relaxar(l):
    """braço de fora solto ao lado do corpo (cotovelo levemente dobrado)"""
    sh = P(l + "Arm"); alvo = sh - U * 0.50 + fora_de(l) * 0.06 + F * 0.06
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, sh - U * 0.25 - F * 0.3)
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, ang in ((1, 20), (2, 25), (3, 15)):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    upd()

X0 = json.load(open(AQUI + "/pinca.json")) if os.path.exists(AQUI + "/pinca.json") else [0.0, 0.07, 0.0, 0.0, 15.0]
def pose(fr, x=None):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / N
    Mh = Wm("Hips"); Mh.translation = O + U * (HZ + 0.003 * math.sin(fase) - O.z); setW("Hips", Mh)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-(1.0 + 0.5 * math.sin(fase)))))
    rotW("Neck", Quaternion(EIXO, math.radians(-9.0))); rotW("Head", Quaternion(EIXO, math.radians(-8.0)))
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
    relaxar("Left")
    Mp = foto_matriz(fr)
    colocar(M_, Mp, x or X0)
    return Mp

def buscar(fr=0):
    """grade grossa no giro da palma e no desvio dos dedos, depois descida coordenada nas 5 variáveis"""
    melhor, x = None, list(X0)
    for g3 in range(-180, 180, 30):
        for g4 in (-40, -20, 0, 20, 40):
            for py in (0.0, 0.05):
                y = [-0.03, py, 0.0, g3, g4]; Mp = pose(fr, y); e = erro(M_, Mp)
                if melhor is None or e[0] < melhor[0]: melhor, x = e, y
    passo = [0.012, 0.012, 0.012, 12.0, 12.0]
    for rodada in range(7):
        for i in range(5):
            for s in (1, -1):
                y = list(x); y[i] += s * passo[i]
                Mp = pose(fr, y); e = erro(M_, Mp)
                if e[0] < melhor[0]: melhor, x = e, y
        passo = [p * 0.6 for p in passo]
    return x, melhor

# ======================== método 2 (16/10/2026): a PINÇA vai ao canto ========================
# y = [giro da palma, desvio dos dedos (em volta do vertical), inclinação dos dedos (para cima/baixo), dobra do indicador,
#      polegar 1 (fechar), polegar 1 (opor), polegar 2-3]
Y0 = [0.0, 0.0, 0.0, 30.0, 25.0, 20.0, 15.0]

def pinca_formar(l, y):
    for d, cv in (("Index", (y[3], y[3] * 1.1, y[3] * 0.5)), ("Middle", (72, 85, 55)), ("Ring", (76, 88, 58)), ("Pinky", (78, 90, 60))):
        for k, ang in zip((1, 2, 3), cv):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
    ty = y[7] if len(y) > 7 else -10                                      # giro do polegar em volta do próprio eixo
    for k, rot in ((1, (y[4], ty, y[5])), (2, (y[6], 0, 0)), (3, (y[6] * 0.8, 0, 0))):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = tuple(math.radians(v) for v in rot)

def orientar(l, Mp, y):
    ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    dedos = (Quaternion(U, math.radians(y[1])) @ ante)
    lado = dedos.cross(U).normalized()
    dedos = (Quaternion(lado, math.radians(y[2])) @ dedos).normalized()
    base = U - dedos * U.dot(dedos)
    palma = Quaternion(dedos, math.radians(y[0])) @ (-base.normalized())
    Rm = quadro_mao(l, dedos, palma)
    Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    pinca_formar(l, y); upd()

def colocar2(l, Mp, y):
    Xk, Yk, Zk = eixos(Mp); C = Mp @ Vector((W / 2 - CANTO, H / 2 - CANTO, 0))
    sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * 0.25 - F * 0.05
    alvo = C - F * 0.08
    for _ in range(4):
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo); orientar(l, Mp, y)
        meio = (ponta(l + "HandThumb3") + ponta(l + "HandIndex3")) * 0.5
        alvo = alvo + (C - meio)

def pose2(fr, y):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / N
    Mh = Wm("Hips"); Mh.translation = O + U * (HZ + 0.003 * math.sin(fase) - O.z); setW("Hips", Mh)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-(1.0 + 0.5 * math.sin(fase)))))
    rotW("Neck", Quaternion(EIXO, math.radians(-9.0))); rotW("Head", Quaternion(EIXO, math.radians(-8.0)))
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
    relaxar("Left")
    Mp = foto_matriz(fr)
    colocar2(M_, Mp, y)
    return Mp

def erro2(l, Mp):
    Xk, Yk, Zk = eixos(Mp); C = Mp @ Vector((W / 2 - CANTO, H / 2 - CANTO, 0))
    pol = ponta(l + "HandThumb3"); ind = ponta(l + "HandIndex3")
    e = (pol - (C + Zk * FOLGA)).length + (ind - (C - Zk * FOLGA)).length
    tw, dob = pulso(l)
    # Eduardo (16/10): dorso da mão para CIMA e pulso SEM torção — a mão só dobra para baixo até o canto
    return e + max(0.0, dob - 70) * 0.004 + max(0.0, tw - 10) * 0.01, e, dob, tw

def buscar2(fr=0):
    melhor, y = None, list(Y0)
    for g0 in (-15, 0, 15):                         # palma para baixo (dorso para cima)
        for g1 in (-40, -20, 0, 20, 40):
            for g2 in (-70, -50, -30, -10):
                t = list(Y0); t[0], t[1], t[2] = g0, g1, g2
                Mp = pose2(fr, t); e = erro2(M_, Mp)
                if melhor is None or e[0] < melhor[0]: melhor, y = e, t
    passo = [6.0, 12.0, 12.0, 10.0, 10.0, 10.0, 10.0]
    for rodada in range(8):
        for i in range(7):
            for s in (1, -1):
                t = list(y); t[i] += s * passo[i]
                Mp = pose2(fr, t); e = erro2(M_, Mp)
                if e[0] < melhor[0]: melhor, y = e, t
        passo = [p * 0.6 for p in passo]
    return y, melhor

# ======================== método 3 (16/10/2026): a FOTO vai para a pinça ========================
# A mão faz a pinça natural (dorso para cima, pulso sem torção); a foto é posta com o canto superior direito entre as
# pontas do polegar (frente) e do indicador (atrás), perpendicular à pinça, pendurada para baixo e virada para os olhos.
# z = [punho dx (direita), dy (cima), dz (frente) a partir do ponto de olhar, giro da palma, desvio, inclinação dos dedos,
#      dobra do indicador, polegar fechar, polegar opor, polegar 2-3]
Z0 = [0.07, -0.12, 0.30, 0.0, 0.0, -40.0, 40.0, 30.0, 15.0, 12.0]
VAO = 0.0135                      # distância entre os centros das pontas = espessura do papel + as duas polpas (medida)

def pinca_foto(l, z, fr=0):
    """posiciona o braço e a mão; devolve a matriz da foto presa na pinça"""
    ref = olhos() + (-L) * z[0] + U * z[1] + F * z[2]
    sh = P(l + "Arm"); polo = sh - U * 0.35 + fora_de(l) * 0.25 - F * 0.05
    ik2(l + "Arm", l + "ForeArm", l + "Hand", ref, polo)
    orientar(l, None, [z[3], z[4], z[5], z[6], z[7], z[8], z[9]])
    for _ in range(2):   # sem torção: o giro em volta do antebraço passa para o antebraço
        Rf = Wm(l + "ForeArm").to_3x3().normalized(); q = (Rf.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
        tw = 2 * math.atan2(q.y, q.w); eixo_ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        Rh = Wm(l + "Hand").to_3x3().normalized()
        rotW(l + "ForeArm", Quaternion(eixo_ante, tw))
        Mh2 = Wm(l + "Hand"); Rn = Rh.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    pinca_formar(l, [0, 0, 0, z[6], z[7], z[8], z[9]]); upd()
    pt, pi = ponta(l + "HandThumb3"), ponta(l + "HandIndex3")
    C = (pt + pi) * 0.5
    zf = (pt - pi).normalized()                                   # frente da imagem: para o lado do polegar
    y = U - zf * U.dot(zf); y.normalize()                         # pendurada: cima da imagem o mais para cima possível
    x = y.cross(zf).normalized()
    R = Matrix((x, y, zf)).transposed()
    M = R.to_4x4(); M.translation = C - x * (W / 2 - CANTO) - y * (H / 2 - CANTO)
    return M, (pt - pi).length

# orientar() recebe Mp mas não usa; aceita None
def nota3(l, z):
    for pb in G.pose.bones:
        if pb.name.startswith(l + "Arm") or pb.name.startswith(l + "ForeArm") or pb.name.startswith(l + "Hand"): pb.matrix_basis.identity()
    upd()
    M, vao = pinca_foto(l, z)
    tw, dob = pulso(l)
    c = M.translation; olho = olhos()
    para_olho = (olho - c).normalized(); zf = Vector(M.to_3x3().col[2]).normalized()
    ang = math.degrees(zf.angle(para_olho))
    dist = (olho - c).length
    n = abs(vao - VAO) * 10 + max(0, ang - 25) * 0.01 + abs(dist - DIST_OLHO) * 2 + max(0, dob - 60) * 0.01 + max(0, tw - 10) * 0.02
    return n, M, vao, ang, dist, tw, dob

def corpo3(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    fase = 2 * math.pi * fr / N
    Mh = Wm("Hips"); Mh.translation = O + U * (HZ + 0.003 * math.sin(fase) - O.z); setW("Hips", Mh)
    for b in ("Spine", "Spine1", "Spine2"): rotW(b, Quaternion(EIXO, math.radians(-(1.0 + 0.5 * math.sin(fase)))))
    rotW("Neck", Quaternion(EIXO, math.radians(-9.0))); rotW("Head", Quaternion(EIXO, math.radians(-8.0)))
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
    relaxar("Left")

def buscar3():
    corpo3(0)
    melhor, z = None, list(Z0)
    for g5 in (-60, -40, -20):
        for g4 in (-30, 0, 30):
            for g3 in (-15, 0, 15):
                t = list(Z0); t[3], t[4], t[5] = g3, g4, g5
                r = nota3(M_, t)
                if melhor is None or r[0] < melhor[0]: melhor, z = r, t
    passo = [0.02, 0.02, 0.02, 6, 10, 10, 8, 8, 8, 8]
    for rodada in range(8):
        for i in range(10):
            for s in (1, -1):
                t = list(z); t[i] += s * passo[i]
                if i == 3 and abs(t[3]) > 20: continue           # palma para baixo (dorso para cima)
                r = nota3(M_, t)
                if r[0] < melhor[0]: melhor, z = r, t
        passo = [p * 0.6 for p in passo]
    return z, melhor

def pose3(fr, z):
    corpo3(fr)
    fase = 2 * math.pi * fr / N
    zz = list(z); zz[1] += 0.004 * math.sin(fase)                 # respira junto
    M, vao = pinca_foto(M_, zz)
    return M

# ---- contato pela PELE (16/10/2026): o papel fica no meio entre a pele do polegar e a do indicador
VERT_T = [i for i, d in enumerate(DONO) if d.startswith(M_ + "HandThumb")]
VERT_I = [i for i, d in enumerate(DONO) if d.startswith(M_ + "HandIndex")]
def pele(idx):
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); Wmx = MESH.matrix_world
    pts = [Wmx @ me.vertices[i].co for i in idx]
    MESH.evaluated_get(dg).to_mesh_clear(); return pts

_pinca_foto_osso = pinca_foto
def pinca_foto(l, z, fr=0):
    M, _ = _pinca_foto_osso(l, z, fr)
    R = M.to_3x3(); x, y, zf = (Vector(R.col[k]).normalized() for k in range(3))
    C = M @ Vector((W / 2 - CANTO, H / 2 - CANTO, 0))
    perto = lambda p: abs((p - C).dot(x)) < 0.025 and abs((p - C).dot(y)) < 0.025     # só a polpa junto do canto
    st = [(p - C).dot(zf) for p in pele(VERT_T) if perto(p)]
    si = [(p - C).dot(zf) for p in pele(VERT_I) if perto(p)]
    if not st or not si: return M, 1.0
    a, b = min(st), max(si)                                        # pele do polegar (frente) e do indicador (atrás)
    M.translation = M.translation + zf * ((a + b) * 0.5)
    return M, a - b                                                # vão entre as peles (o papel tem ~0,3 mm)

VAO = 0.0008
DIST_OLHO = 0.36                  # Eduardo (16/10): braço esticado para a frente, foto longe do rosto
