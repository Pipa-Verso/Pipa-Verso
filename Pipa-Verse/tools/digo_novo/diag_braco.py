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
NQ = 32; PASSO = 0.42; ALT_PE = 0.065; BAIXA = 0.045; BOB = 0.012; GIRO_Q = 5.0; GIRO_T = 4.0; BALANCO = 16.0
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
    apontar(f"{L}UpLeg", joelho - h); apontar(f"{L}Leg", (h + u * d) - joelho)


def pe(L, fase):
    """tornozelo e rotação do pé (positivo = calcanhar sobe) na fase 0..1 (0 = calcanhar toca na frente)"""
    a0 = cab_rest(f"{L}Foot"); bola0 = cab_rest(f"{L}ToeBase"); v = bola0 - a0
    if fase < 0.6:
        s = fase / 0.6; dy = -PASSO / 2 + PASSO * s                      # da frente (−y) para trás
        ang = 0.0 if fase < 0.42 else 26.0 * ((fase - 0.42) / 0.18) ** 1.5
        rot = Matrix.Rotation(math.radians(ang), 3, 'X')
        bola = Vector((bola0.x, bola0.y + dy, bola0.z))
        return bola - rot @ v, rot
    s = (fase - 0.6) / 0.4; e = 0.5 - 0.5 * math.cos(math.pi * s)
    dy = PASSO / 2 - PASSO * e
    ang = 26.0 * (1 - s) ** 2 - (8.0 * math.sin(math.pi * (s - 0.6) / 0.4) if s > 0.6 else 0.0)
    rot = Matrix.Rotation(math.radians(ang), 3, 'X')
    sobe = ALT_PE * math.sin(math.pi * s) ** 1.2
    if ang > 0: sobe += (rot @ v - v).length * 0.0                     # (o levantar do calcanhar já está no ângulo)
    return Vector((a0.x, a0.y + dy, a0.z + sobe + (0.035 * (1 - s / 0.3) if s < 0.3 else 0.0))), rot


def pose(q, ABRE):
    zera(); f = (q % NQ) / NQ; w = 2 * math.pi * f
    dz = -BAIXA - BOB * math.cos(2 * w); dx = 0.012 * math.sin(w)
    qq = Quaternion((0, 0, 1), math.radians(GIRO_Q * math.cos(w))) @ Quaternion((0, 1, 0), math.radians(2.0 * math.sin(w)))
    girar("Hips", qq, Vector((dx, 0, dz)))
    for n in ("Spine1", "Spine2"):
        girar(n, Quaternion((0, 0, 1), math.radians(-GIRO_T * math.cos(w))) @ Quaternion((1, 0, 0), math.radians(-3)))
    girar("Neck", Quaternion((0, 0, 1), math.radians(0.5 * GIRO_T * math.cos(w))))
    girar("Head", Quaternion((1, 0, 0), math.radians(2)))
    for L, fase in (("Left", f), ("Right", (f + 0.5) % 1)):
        tz, rot = pe(L, fase); ik(L, tz)
        apontar(f"{L}Foot", rot @ (cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot")))
        dedo = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}ToeBase")
        apontar(f"{L}ToeBase", dedo if fase < 0.6 else rot @ dedo)
    for L, sx, fase in (("Left", 1, f), ("Right", -1, (f + 0.5) % 1)):
        # braço vai à frente quando a perna do MESMO lado vai para trás (fase 0: perna à frente → braço atrás)
        bal = BALANCO * math.cos(2 * math.pi * (fase - 0.06))           # >0 = braço para trás
        d = Matrix.Rotation(-math.radians(ABRE) * sx, 3, 'Y') @ Vector((0, 0, -1))   # +x para a esquerda
        d = Matrix.Rotation(math.radians(bal), 3, 'X') @ d                # gira em X: −Z vai para +Y (trás) com bal>0
        apontar(f"{L}Arm", d)
        cot = 15 + 20 * max(0.0, -bal / BALANCO)                          # cotovelo dobra mais com o braço à frente
        eixo = d.cross(FRENTE).normalized(); fd = Matrix.Rotation(math.radians(cot), 3, eixo) @ d
        if fd.y > d.y: fd = Matrix.Rotation(math.radians(-cot), 3, eixo) @ d
        apontar(f"{L}ForeArm", fd)
        apontar(f"{L}Hand", Matrix.Rotation(math.radians(6) * sx, 3, 'Y') @ fd)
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
    pior = 0.0; n_dentro = 0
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
            prof = -float(np.dot(co[i] - co[t], no[t])) + 0.015
            if d < 0.06 and prof > 0: n_dentro += 1; pior = max(pior, prof)
    return n_dentro, pior



ABRE = float(globals().get("ABRE_T", 22))
import collections
for q in (0, 8, 16, 24):
    mod.show_viewport = False; pose(q, ABRE); mod.show_viewport = True
    ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
    co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    no = np.empty(nv * 3); me.vertices.foreach_get("normal", no); no = no.reshape(-1, 3); ev.to_mesh_clear()
    kd = KDTree(len(tronco))
    for i, t in enumerate(tronco): kd.insert(co[t], i)
    kd.balance()
    cont = collections.Counter(); prof_max = collections.defaultdict(float)
    for i in amostra_b:
        _, j, d = kd.find(Vector(co[i])); t = tronco[j]
        prof = -float(np.dot(co[i] - co[t], no[t]))
        if d < 0.06 and prof > -0.015:
            k = (dom[i], dom[t], int(dist_ombro[i] * 20) * 5); cont[k] += 1; prof_max[k] = max(prof_max[k], prof)
    print("q", q, [(k, n, round(100 * prof_max[k], 1)) for k, n in cont.most_common(6)])
