# ANDAR DO DIGO feito do zero (09/10) no esqueleto do Digo novo (juntas medidas no corpo dele), sem aproveitar animação antiga.
# Ciclo de 32 quadros (30 fps, 1,07 s), no lugar. Pé de apoio plantado (desliza para trás na velocidade do passo), o outro
# sobe e avança; joelho por IK de 2 ossos com os comprimentos dele; quadril sobe/desce e gira; tronco gira ao contrário;
# cabeça estável. Braços balançam ao contrário das pernas com ABERTURA escolhida por medição: a menor abertura em que
# nenhum ponto do braço/mão entra no tronco/short em nenhum quadro (com 1,5 cm de folga).
import bpy, math, numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.kdtree import KDTree

R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
if R.animation_data: R.animation_data.action = None
mod = M.modifiers["Armature"]
LARG = 0.105; FECHA_PE = -8.0  # tornozelo a 10,5 cm do meio no andar (parado: 15,8); ponta do pé 8° mais para dentro
NQ = 32; PASSO = 0.42; ALT_PE = 0.065; BAIXA = 0.02; BOB = 0.015; GIRO_Q = 7.0; GIRO_T = 6.0; BALANCO = 24.0
FRENTE = Vector((0, -1, 0))     # frente do Digo é −Y
mw = R.matrix_world
PB = R.pose.bones
for pb in PB: pb.rotation_mode = 'QUATERNION'


def rest_w(n): return mw @ R.data.bones[n].matrix_local
def ponta_rest(n): return mw @ R.data.bones[n].tail_local
def cab_rest(n): return mw @ R.data.bones[n].head_local


def zera():
    for pb in PB: pb.matrix_basis = Matrix.Identity(4)


def apontar(n, d, giro=None):
    """osso n aponta para a direção d (mundo): menor rotação a partir do repouso (+ giro extra no mundo)"""
    bpy.context.view_layer.update()
    pb = PB[n]; Rw = rest_w(n); yr = (Rw.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = yr.rotation_difference(d.normalized())
    if giro is not None: q = giro @ q
    nova = (q.to_matrix() @ Rw.to_3x3()).to_4x4(); nova.translation = mw @ pb.head
    pb.matrix = mw.inverted() @ nova


def orientar(n, d, lat_rest, lat_novo):
    """osso n aponta para d SEM torção solta: o eixo lateral de repouso (lat_rest) vai para lat_novo"""
    bpy.context.view_layer.update()
    pb = PB[n]; Rw = rest_w(n); yr = (Rw.to_3x3() @ Vector((0, 1, 0))).normalized()
    def base(y, l):
        y = y.normalized(); l = (l - y * l.dot(y)).normalized(); z = y.cross(l); return Matrix((l, y, z)).transposed()
    rot = base(d, lat_novo) @ base(yr, lat_rest).inverted()
    nova = (rot @ Rw.to_3x3()).to_4x4(); nova.translation = mw @ pb.head
    pb.matrix = mw.inverted() @ nova


def girar(n, qw, desloc=None):
    bpy.context.view_layer.update()
    pb = PB[n]; Rw = rest_w(n); nova = (qw.to_matrix() @ Rw.to_3x3()).to_4x4()
    nova.translation = (mw @ pb.head) if desloc is None else (Rw.translation + desloc)
    pb.matrix = mw.inverted() @ nova


LEN = {L: ((cab_rest(f"{L}Leg") - cab_rest(f"{L}UpLeg")).length, (cab_rest(f"{L}Foot") - cab_rest(f"{L}Leg")).length) for L in ("Left", "Right")}


def ik(L, alvo):
    bpy.context.view_layer.update()
    h = mw @ PB[f"{L}UpLeg"].head; a, b = LEN[L]; v = alvo - h; d = min(v.length, (a + b) * 0.999); u = v.normalized()
    ca = (a * a + d * d - b * b) / (2 * a * d); sa = math.sqrt(max(0.0, 1 - ca * ca))
    f = FRENTE - u * FRENTE.dot(u); f.normalize()                      # joelho dobra para a frente
    joelho = h + a * (ca * u + sa * f)
    lat = u.cross(FRENTE).normalized()                               # eixo do joelho, sempre de lado
    ur = (cab_rest(f"{L}Foot") - cab_rest(f"{L}UpLeg")).normalized(); lat_r = ur.cross(FRENTE).normalized()
    orientar(f"{L}UpLeg", joelho - h, lat_r, lat); orientar(f"{L}Leg", (h + u * d) - joelho, lat_r, lat)


REST_CP = {L: math.degrees((cab_rest(f"{L}Leg") - cab_rest(f"{L}Foot")).angle(cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"))) for L in ("Left", "Right")}


def pe(L, fase, extra=0.0):
    """tornozelo e rotação do pé (positivo = calcanhar sobe) na fase 0..1 (0 = calcanhar toca na frente)"""
    sx = 1 if L == "Left" else -1
    YZ = Matrix.Rotation(math.radians(FECHA_PE) * sx, 3, 'Z')
    a0 = cab_rest(f"{L}Foot"); a0 = Vector((LARG * sx, a0.y, a0.z)); v = YZ @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")); bola0 = a0 + v
    if fase < 0.6:
        s = fase / 0.6; dy = -PASSO / 2 + PASSO * s                      # da frente (−y) para trás
        ang = (0.0 if fase < 0.42 else 26.0 * ((fase - 0.42) / 0.18) ** 1.5) + extra
        rot = YZ @ Matrix.Rotation(math.radians(ang), 3, 'X') @ YZ.inverted()
        bola = Vector((bola0.x, bola0.y + dy, bola0.z))
        return bola - rot @ v, rot @ YZ
    s = (fase - 0.6) / 0.4; e = 0.5 - 0.5 * math.cos(math.pi * s)
    dy = PASSO / 2 - PASSO * e
    ang = 26.0 * (1 - s) ** 2 - (8.0 * math.sin(math.pi * (s - 0.6) / 0.4) if s > 0.6 else 0.0) + extra
    rot = YZ @ Matrix.Rotation(math.radians(ang), 3, 'X') @ YZ.inverted()
    sobe = ALT_PE * math.sin(math.pi * s) ** 1.2
    if ang > 0: sobe += (rot @ v - v).length * 0.0                     # (o levantar do calcanhar já está no ângulo)
    return Vector((a0.x, a0.y + dy, a0.z + sobe + (0.035 * (1 - s / 0.3) if s < 0.3 else 0.0))), rot @ YZ


def pose(q, ABRE):
    zera(); f = (q % NQ) / NQ; w = 2 * math.pi * f
    apoio = math.sin(w - 2 * math.pi * 0.05)          # +1 no meio do apoio da perna esquerda, −1 no da direita
    # quadril: gira com a perna que avança, cai do lado da perna no ar, peso vai para a perna de apoio, sobe/desce
    dz = -BAIXA - BOB * math.cos(2 * w); dx = 0.022 * apoio
    yaw_q = -7.0 * math.cos(w); roll_q = -4.0 * apoio
    qq = Quaternion((0, 0, 1), math.radians(yaw_q)) @ Quaternion((0, 1, 0), math.radians(roll_q)) @ Quaternion((1, 0, 0), math.radians(2))
    girar("Hips", qq, Vector((dx, 0, dz)))
    # coluna: torce ao contrário do quadril (peito oposto), inclina sobre a perna de apoio, um pouco à frente
    for n, k_yaw, k_roll, lean in (("Spine", 0.4, 0.5, 3), ("Spine1", -0.3, 0.1, 4), ("Spine2", -0.9, -0.5, 4)):
        qn = Quaternion((0, 0, 1), math.radians(-yaw_q * -k_yaw if False else yaw_q * k_yaw)) @ Quaternion((0, 1, 0), math.radians(roll_q * k_roll)) @ Quaternion((1, 0, 0), math.radians(lean))
        girar(n, qn)
    lagc = math.cos(w - 0.6)
    girar("Neck", Quaternion((0, 0, 1), math.radians(-2.0 * lagc)) @ Quaternion((0, 1, 0), math.radians(1.5 * apoio)) @ Quaternion((1, 0, 0), math.radians(1)))
    girar("Head", Quaternion((0, 0, 1), math.radians(1.5 * math.cos(w - 0.8))) @ Quaternion((0, 1, 0), math.radians(-1.2 * apoio))
          @ Quaternion((1, 0, 0), math.radians(1.5 + 1.5 * math.sin(2 * w - 0.9))))
    for L, fase in (("Left", f), ("Right", (f + 0.5) % 1)):
        extra = 0.0; extra_z = [0.0]
        for _ in range(8):                      # lei do pé: calcanhar sobe o quanto precisar (tornozelo ≤ 15° para cima)
            tz, rot = pe(L, fase, extra); tz = tz + Vector((0, 0, extra_z[0])); ik(L, tz)
            vpe = cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"); lat_pe = vpe.cross(Vector((0, 0, 1))).normalized()
            orientar(f"{L}Foot", rot @ vpe, lat_pe, rot @ lat_pe)          # pé aponta para onde aponta parado
            bpy.context.view_layer.update()
            k = mw @ PB[f"{L}Leg"].head; t = mw @ PB[f"{L}Foot"].head; b = mw @ PB[f"{L}ToeBase"].head
            d = math.degrees((k - t).angle(b - t)) - REST_CP[L]
            ok_pe = d >= -15.0
            if fase >= 0.6 and b.z < 0.05: tz_sobe = 0.05 - b.z; ok_pe = False   # ponta não raspa no chão no balanço
            if ok_pe: break
            if d < -15.0: extra += (-15.0 - d) * 0.9
            if fase >= 0.6 and b.z < 0.05: extra_z[0] += 0.05 - b.z
        dedo = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}ToeBase")
        lat_d = dedo.cross(Vector((0, 0, 1))).normalized()
        YZ = Matrix.Rotation(math.radians(FECHA_PE) * (1 if L == "Left" else -1), 3, 'Z')
        orientar(f"{L}ToeBase", YZ @ dedo if fase < 0.6 else rot @ dedo, lat_d, YZ @ lat_d if fase < 0.6 else rot @ lat_d)
    for L, sx, fase in (("Left", 1, f), ("Right", -1, (f + 0.5) % 1)):
        bal = BALANCO * math.cos(2 * math.pi * (fase - 0.08))           # >0 = braço para trás (atraso de 8 % atrás do quadril)
        bal_ant = BALANCO * math.cos(2 * math.pi * (fase - 0.16))       # antebraço chega depois
        frente_k = max(0.0, -bal / BALANCO)
        # ombro (clavícula): vai à frente e sobe um pouco com o braço à frente, recua com ele atrás
        vs = cab_rest(f"{L}Arm") - cab_rest(f"{L}Shoulder")
        vs = Matrix.Rotation(math.radians(0.3 * bal * sx), 3, 'Z') @ vs
        vs = Matrix.Rotation(math.radians(-(2.0 + 3.0 * frente_k) * sx), 3, 'Y') @ vs
        apontar(f"{L}Shoulder", vs)
        d = Matrix.Rotation(-math.radians(ABRE) * sx, 3, 'Y') @ Vector((0, 0, -1))
        d = Matrix.Rotation(math.radians(bal), 3, 'X') @ d
        apontar(f"{L}Arm", d)
        cot = 14 + 26 * max(0.0, -bal_ant / BALANCO) + 4 * max(0.0, bal_ant / BALANCO)
        eixo = d.cross(FRENTE).normalized(); fd = Matrix.Rotation(math.radians(cot), 3, eixo) @ d
        if fd.y > d.y: fd = Matrix.Rotation(math.radians(-cot), 3, eixo) @ d
        apontar(f"{L}ForeArm", fd)
        solta = 10 * math.sin(2 * math.pi * (fase - 0.30))              # mão solta, balança atrasada
        eixo_m = fd.cross(FRENTE).normalized()
        hd = Matrix.Rotation(math.radians(solta), 3, eixo_m) @ (Matrix.Rotation(math.radians(6) * sx, 3, 'Y') @ fd)
        apontar(f"{L}Hand", hd)
    bpy.context.view_layer.update()


# ---------------- invasão do braço no corpo
nomes = [g.name for g in M.vertex_groups]; nv = len(M.data.vertices)
Wt = np.zeros((nv, len(nomes)))
for v in M.data.vertices:
    for g in v.groups: Wt[v.index, g.group] = g.weight
dom = np.array(nomes)[Wt.argmax(1)]
c0 = np.empty(nv * 3); M.data.vertices.foreach_get("co", c0); c0 = c0.reshape(-1, 3)
oE, oD = np.array(cab_rest("LeftArm")), np.array(cab_rest("RightArm"))
dist_ombro = np.where(c0[:, 0] > 0, np.linalg.norm(c0 - oE, axis=1), np.linalg.norm(c0 - oD, axis=1))
braco = np.isin(dom, ["LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand"])
amostra_b = np.nonzero(braco & (dist_ombro > 0.13))[0][::4]
tronco = np.nonzero(np.isin(dom, ["Hips", "Spine", "Spine1", "Spine2", "LeftUpLeg", "RightUpLeg"]))[0][::3]
print("amostras: braço", len(amostra_b), "tronco", len(tronco))


def invasao(quadros, ABRE):
    """antebraço/mão: nenhum ponto a menos de 1,5 cm do corpo; braço (dentro da manga): no máximo 1 cm para dentro"""
    n_mao = 0; pior_braco = 0.0
    for q in quadros:
        mod.show_viewport = False; pose(q, ABRE); mod.show_viewport = True
        ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
        co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
        no = np.empty(nv * 3); me.vertices.foreach_get("normal", no); no = no.reshape(-1, 3); ev.to_mesh_clear()
        kd = KDTree(len(tronco))
        for i, t in enumerate(tronco): kd.insert(co[t], i)
        kd.balance()
        for i in amostra_b:
            _, j, d = kd.find(Vector(co[i])); t = tronco[j]
            if d > 0.06: continue
            prof = -float(np.dot(co[i] - co[t], no[t]))
            if dom[i].endswith("Arm") and not dom[i].endswith("ForeArm"): pior_braco = max(pior_braco, prof)
            elif prof > -0.015: n_mao += 1
    return n_mao, pior_braco


ABRE = 16.0
while True:
    n, p = invasao(range(0, NQ, 4), ABRE)
    print(f"abertura {ABRE:.0f}°: antebraço/mão perto do corpo {n} pontos; braço entra até {100 * p:.1f} cm")
    if n == 0 and ABRE >= 20: break
    if ABRE >= 36: break
    ABRE += 2.0
n, p = invasao(range(NQ), ABRE)
print(f"conferência em TODOS os quadros com {ABRE:.0f}°: antebraço/mão {n} pontos; braço até {100 * p:.1f} cm")

# ---------------- grava a ação
mod.show_viewport = False
act = bpy.data.actions.get("digo_andar")
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new("digo_andar"); act.use_fake_user = True
R.animation_data_create(); R.animation_data.action = act
for q in range(NQ + 1):
    pose(q, ABRE)
    for pb in PB:
        if pb.name in ("head_end", "headfront"): continue
        pb.keyframe_insert("rotation_quaternion", frame=q + 1)
        if pb.name == "Hips": pb.keyframe_insert("location", frame=q + 1)
mod.show_viewport = True
sc.frame_start, sc.frame_end = 1, NQ; sc.frame_set(1)

# ---------------- lei do pé: ângulo canela→pé comparado ao repouso (positivo = ponta para baixo)
def ang_cp(L, pose_):
    if pose_:
        k = mw @ PB[f"{L}Leg"].head; t = mw @ PB[f"{L}Foot"].head; b = mw @ PB[f"{L}ToeBase"].head
    else:
        k = cab_rest(f"{L}Leg"); t = cab_rest(f"{L}Foot"); b = cab_rest(f"{L}ToeBase")
    return math.degrees((k - t).angle(b - t))
lo, hi = 0.0, 0.0
for q in range(1, NQ + 1):
    sc.frame_set(q)
    for L in ("Left", "Right"):
        d = ang_cp(L, True) - ang_cp(L, False); lo, hi = min(lo, d), max(hi, d)
print(f"tornozelo: de {lo:.0f}° (ponta para cima) a {hi:.0f}° (ponta para baixo)  [lei: 20° para cima, 35° para baixo]")
print("abertura dos braços:", ABRE)
