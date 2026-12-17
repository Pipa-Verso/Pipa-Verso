# Base comum das animações do Digo feitas do zero (09/10), tirada do andar APROVADO (digo_andar_APROVADA.py):
# esqueleto Digo_novo_rig (juntas medidas), orientar sem torção solta, IK de perna, pé com a lei do tornozelo,
# braço com abertura/folga medida, conferência de invasão do braço no corpo e gravação da ação.
import bpy, math, numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.kdtree import KDTree

R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
mod = M.modifiers["Armature"]
mw = R.matrix_world
PB = R.pose.bones
FRENTE = Vector((0, -1, 0))
LADOS = (("Left", 1), ("Right", -1))


def preparar():
    for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
    if R.animation_data: R.animation_data.action = None
    for pb in PB: pb.rotation_mode = 'QUATERNION'


def rest_w(n): return mw @ R.data.bones[n].matrix_local
def ponta_rest(n): return mw @ R.data.bones[n].tail_local
def cab_rest(n): return mw @ R.data.bones[n].head_local
def cab(n): return mw @ PB[n].head


def zera():
    for pb in PB: pb.matrix_basis = Matrix.Identity(4)


def apontar(n, d):
    bpy.context.view_layer.update()
    pb = PB[n]; Rw = rest_w(n); yr = (Rw.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = yr.rotation_difference(d.normalized())
    nova = (q.to_matrix() @ Rw.to_3x3()).to_4x4(); nova.translation = mw @ pb.head
    pb.matrix = mw.inverted() @ nova


def orientar(n, d, lat_rest, lat_novo):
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


def Q(eixo, graus): return Quaternion(eixo, math.radians(graus))
def QZ(g): return Q((0, 0, 1), g)
def QY(g): return Q((0, 1, 0), g)
def QX(g): return Q((1, 0, 0), g)     # + inclina para a frente (topo vai para −y)


LEN = {L: ((cab_rest(f"{L}Leg") - cab_rest(f"{L}UpLeg")).length, (cab_rest(f"{L}Foot") - cab_rest(f"{L}Leg")).length) for L, _ in LADOS}
REST_CP = {L: math.degrees((cab_rest(f"{L}Leg") - cab_rest(f"{L}Foot")).angle(cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"))) for L, _ in LADOS}


def ik(L, alvo):
    bpy.context.view_layer.update()
    h = cab(f"{L}UpLeg"); a, b = LEN[L]; v = alvo - h; d = min(v.length, (a + b) * 0.999); u = v.normalized()
    ca = (a * a + d * d - b * b) / (2 * a * d); sa = math.sqrt(max(0.0, 1 - ca * ca))
    f = FRENTE - u * FRENTE.dot(u); f.normalize()
    joelho = h + a * (ca * u + sa * f)
    lat = u.cross(FRENTE).normalized()
    ur = (cab_rest(f"{L}Foot") - cab_rest(f"{L}UpLeg")).normalized(); lat_r = ur.cross(FRENTE).normalized()
    orientar(f"{L}UpLeg", joelho - h, lat_r, lat); orientar(f"{L}Leg", (h + u * d) - joelho, lat_r, lat)


def YZ(L, graus=-8.0):
    return Matrix.Rotation(math.radians(graus) * (1 if L == "Left" else -1), 3, 'Z')


def tornozelo_graus(L):
    bpy.context.view_layer.update()
    k, t, b = cab(f"{L}Leg"), cab(f"{L}Foot"), cab(f"{L}ToeBase")
    return math.degrees((k - t).angle(b - t)) - REST_CP[L]


def perna(L, bola_ou_tornozelo, pitch, yz, pela_bola=True, limite=-15.0, chao_bola=None):
    """Põe a perna: pé girado pitch (+ = calcanhar sobe) em volta da bola (pela_bola) ou com o tornozelo no alvo.
    Respeita a lei do pé: se o tornozelo passar de `limite` para cima, o calcanhar sobe mais."""
    vpe = cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"); lat_pe = vpe.cross(Vector((0, 0, 1))).normalized()
    v = yz @ vpe; extra = 0.0; sobe = 0.0
    for _ in range(8):
        rot = yz @ Matrix.Rotation(math.radians(pitch + extra), 3, 'X') @ yz.inverted()
        tz = (bola_ou_tornozelo - rot @ v) if pela_bola else bola_ou_tornozelo
        tz = tz + Vector((0, 0, sobe))
        ik(L, tz); orientar(f"{L}Foot", rot @ v, lat_pe, rot @ (yz @ lat_pe))
        d = tornozelo_graus(L)
        dedo_ = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}ToeBase")
        rot_d = (yz if (pela_bola and pitch + extra > 0) else rot @ yz)
        bz = min(cab(f"{L}ToeBase").z, (cab(f"{L}ToeBase") + rot_d @ dedo_).z)     # bola e ponta do pé
        ok = d >= limite
        if chao_bola is not None and bz < chao_bola - 0.002: sobe += chao_bola - bz; ok = False
        if ok: break
        if d < limite: extra += (limite - d) * 0.9
    dedo = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}ToeBase"); lat_d = dedo.cross(Vector((0, 0, 1))).normalized()
    if pela_bola and pitch + extra > 0:
        orientar(f"{L}ToeBase", yz @ dedo, lat_d, yz @ lat_d)       # dedos no chão
    else:
        orientar(f"{L}ToeBase", rot @ (yz @ dedo), lat_d, rot @ (yz @ lat_d))


def braco(L, abre, frente_graus, cotovelo, ombro_frente=0.0, ombro_sobe=0.0, mao_solta=0.0, cotovelo_eixo=None, braco_dir=None, ante_dir=None, mao_dir=None, palma=None):
    """Braço: abertura lateral, balanço (+ = para trás), cotovelo dobrando para a frente. Ou direções dadas no mundo."""
    sx = 1 if L == "Left" else -1
    vs = cab_rest(f"{L}Arm") - cab_rest(f"{L}Shoulder")
    vs = Matrix.Rotation(math.radians(ombro_frente * sx), 3, 'Z') @ vs
    vs = Matrix.Rotation(math.radians(-ombro_sobe * sx), 3, 'Y') @ vs
    apontar(f"{L}Shoulder", vs)
    if braco_dir is None:
        d = Matrix.Rotation(-math.radians(abre) * sx, 3, 'Y') @ Vector((0, 0, -1))
        d = Matrix.Rotation(math.radians(frente_graus), 3, 'X') @ d
    else:
        d = braco_dir.normalized()
    apontar(f"{L}Arm", d)
    if ante_dir is None:
        eixo = d.cross(FRENTE).normalized() if cotovelo_eixo is None else cotovelo_eixo
        fd = Matrix.Rotation(math.radians(cotovelo), 3, eixo) @ d
        if fd.y > d.y and cotovelo_eixo is None: fd = Matrix.Rotation(math.radians(-cotovelo), 3, eixo) @ d
    else:
        fd = ante_dir.normalized()
    if palma is None: apontar(f"{L}ForeArm", fd)
    else: orientar(f"{L}ForeArm", fd, Vector((0, 0, -1)), palma)        # palma (repouso: para baixo) virada para `palma`
    if mao_dir is None:
        eixo_m = fd.cross(FRENTE).normalized() if fd.cross(FRENTE).length > 1e-3 else Vector((1, 0, 0))
        hd = Matrix.Rotation(math.radians(mao_solta), 3, eixo_m) @ (Matrix.Rotation(math.radians(6) * sx, 3, 'Y') @ fd)
    else:
        hd = mao_dir
    if palma is None: apontar(f"{L}Hand", hd)
    else: orientar(f"{L}Hand", hd, Vector((0, 0, -1)), palma)


# ---------------- conferência: antebraço/mão longe do corpo
_cache = {}
def _grupos():
    if _cache: return _cache
    nomes = [g.name for g in M.vertex_groups]; nv = len(M.data.vertices)
    Wt = np.zeros((nv, len(nomes)))
    for v in M.data.vertices:
        for g in v.groups: Wt[v.index, g.group] = g.weight
    dom = np.array(nomes)[Wt.argmax(1)]
    amostra = np.nonzero(np.isin(dom, ["LeftForeArm", "LeftHand", "RightForeArm", "RightHand"]))[0][::4]
    tronco = np.nonzero(np.isin(dom, ["Hips", "Spine", "Spine1", "Spine2", "LeftUpLeg", "RightUpLeg", "Neck", "Head"]))[0][::3]
    _cache.update(nv=nv, dom=dom, amostra=amostra, tronco=tronco); return _cache


def invasao(pose, quadros, folga=0.015, toque_ok=None):
    """conta pontos de antebraço/mão a menos de `folga` do corpo (ou dentro). toque_ok(q) → True ignora o quadro (contato intencional)."""
    g = _grupos(); nv, amostra, tronco = g["nv"], g["amostra"], g["tronco"]
    n = 0; pior = -1.0; qp = None
    for q in quadros:
        if toque_ok and toque_ok(q): continue
        mod.show_viewport = False; pose(q); mod.show_viewport = True
        ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh()
        co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
        no = np.empty(nv * 3); me.vertices.foreach_get("normal", no); no = no.reshape(-1, 3); ev.to_mesh_clear()
        kd = KDTree(len(tronco))
        for i, t in enumerate(tronco): kd.insert(co[t], i)
        kd.balance()
        for i in amostra:
            _, j, d = kd.find(Vector(co[i])); t = tronco[j]
            if d > 0.06: continue
            prof = -float(np.dot(co[i] - co[t], no[t]))
            if prof > -folga:
                n += 1
                if prof > pior: pior = prof; qp = q
    mod.show_viewport = True
    return n, pior, qp


def gravar(nome, pose, nq, ciclo=True):
    mod.show_viewport = False
    act = bpy.data.actions.get(nome)
    if act: bpy.data.actions.remove(act)
    act = bpy.data.actions.new(nome); act.use_fake_user = True
    R.animation_data_create(); R.animation_data.action = act
    for q in range(nq + (1 if ciclo else 0)):
        pose(q)
        for pb in PB:
            if pb.name in ("head_end", "headfront"): continue
            pb.keyframe_insert("rotation_quaternion", frame=q + 1)
            if pb.name == "Hips": pb.keyframe_insert("location", frame=q + 1)
    mod.show_viewport = True
    sc.frame_start, sc.frame_end = 1, nq if ciclo else nq
    sc.frame_set(1)
    return act


def lei_pe(nq):
    lo, hi = 0.0, 0.0
    for q in range(1, nq + 1):
        sc.frame_set(q)
        for L, _ in LADOS:
            d = tornozelo_graus(L); lo, hi = min(lo, d), max(hi, d)
    return lo, hi


def chao(nq):
    """menor altura da sola (bola e tornozelo) em todos os quadros: nada pode entrar no chão"""
    m = 9.0
    for q in range(1, nq + 1):
        sc.frame_set(q)
        for L, _ in LADOS:
            m = min(m, cab(f"{L}ToeBase").z, (mw @ PB[f"{L}ToeBase"].tail).z)
    return m


def perna_livre(L, tornozelo, plantar, yz, chao_min=0.045, dedos_deitados=0.0):
    """Pé no ar: segue a canela (como parado) + `plantar` graus de ponta para baixo; a ponta nunca entra no chão."""
    vpe = cab_rest(f"{L}ToeBase") - cab_rest(f"{L}Foot"); lat_pe = vpe.cross(Vector((0, 0, 1))).normalized()
    dedo = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}ToeBase"); lat_d = dedo.cross(Vector((0, 0, 1))).normalized()
    sobe = 0.0
    for _ in range(6):
        ik(L, tornozelo + Vector((0, 0, sobe))); bpy.context.view_layer.update()
        Rl = (mw @ PB[f"{L}Leg"].matrix).to_3x3().normalized() @ rest_w(f"{L}Leg").to_3x3().normalized().inverted()
        lat = (cab(f"{L}Foot") - cab(f"{L}UpLeg")).cross(FRENTE).normalized()
        rp = Matrix.Rotation(math.radians(abs(plantar)), 3, lat) @ Rl
        desce = (rp @ (yz @ vpe)).z < (Rl @ (yz @ vpe)).z
        if desce != (plantar > 0): rp = Matrix.Rotation(math.radians(-abs(plantar)), 3, lat) @ Rl   # + ponta para baixo, − para cima
        orientar(f"{L}Foot", rp @ (yz @ vpe), lat_pe, rp @ (yz @ lat_pe))
        dd_ = (rp @ (yz @ dedo)).lerp(yz @ dedo, dedos_deitados)           # dedos ainda dobrados logo depois de sair do chão
        orientar(f"{L}ToeBase", dd_, lat_d, (rp @ (yz @ lat_d)).lerp(yz @ lat_d, dedos_deitados))
        bpy.context.view_layer.update()
        bz = min(cab(f"{L}ToeBase").z, (mw @ PB[f"{L}ToeBase"].tail).z)
        if bz >= chao_min - 0.002: break
        sobe += chao_min - bz


def braco_ik(L, pulso, polo, mao_dir, palma, ombro_sobe=1.5, ombro_frente=0.0, iter=3):
    """Braço por IK de 2 ossos: o pulso vai exatamente a `pulso` (corrige pelo erro medido); cotovelo para o lado de `polo`."""
    alvo = pulso.copy()
    for _ in range(iter):
        bpy.context.view_layer.update()
        om = cab(f"{L}Arm"); la = (cab_rest(f"{L}ForeArm") - cab_rest(f"{L}Arm")).length; lf = (cab_rest(f"{L}Hand") - cab_rest(f"{L}ForeArm")).length
        v = alvo - om; dd = min(v.length, (la + lf) * 0.999); u = v.normalized()
        ca = (la * la + dd * dd - lf * lf) / (2 * la * dd); sa = math.sqrt(max(0.0, 1 - ca * ca))
        p = (polo - u * polo.dot(u)).normalized()
        cotov = om + la * (ca * u + sa * p)
        braco(L, 0, 0, 0, ombro_sobe=ombro_sobe, ombro_frente=ombro_frente, braco_dir=(cotov - om), ante_dir=(om + u * dd - cotov),
              mao_dir=mao_dir, palma=palma)
        bpy.context.view_layer.update()
        alvo = alvo + (pulso - cab(f"{L}Hand"))


# ---------------- contato mão ↔ cabeça (ou outra parte): penetração medida na malha deformada
def _verts(dominantes, passo=1):
    g = _grupos(); return np.nonzero(np.isin(g["dom"], dominantes))[0][::passo]


def malha_atual():
    estava = mod.show_viewport; mod.show_viewport = True; bpy.context.view_layer.update()
    try: return _malha_atual()
    finally: mod.show_viewport = estava


def _malha_atual():
    ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh(); nv = len(me.vertices)
    co = np.empty(nv * 3); me.vertices.foreach_get("co", co); no = np.empty(nv * 3); me.vertices.foreach_get("normal", no)
    ev.to_mesh_clear(); W = np.array(M.matrix_world)
    return co.reshape(-1, 3) @ W[:3, :3].T + W[:3, 3], no.reshape(-1, 3) @ W[:3, :3].T


def penetracao(maos_idx, alvo_idx):
    """maior profundidade (m) de pontos da mão para dentro da superfície do alvo (positivo = dentro) e a normal média lá"""
    co, no = malha_atual()
    kd = KDTree(len(alvo_idx))
    for i, t in enumerate(alvo_idx): kd.insert(co[t], i)
    kd.balance()
    pior = -1.0; nrm = Vector((0, 0, 1))
    for i in maos_idx:
        _, j, d = kd.find(Vector(co[i]))
        if d > 0.20: continue
        t = alvo_idx[j]; prof = -float(np.dot(co[i] - co[t], no[t])) if d < 0.02 else -d
        if prof > pior: pior = prof; nrm = Vector(no[t]).normalized()
    return pior, nrm


# ---------------- braço com osso de torção (11/10, do frustrado aprovado): o Arm só aponta, o ArmTwist leva o giro do
# braço, o antebraço prona/supina até `pron_max`, a mão só dobra no pulso. Nada torce a manga nem o cotovelo.
PALMA_R = Vector((0, 0, -1))


def braco_torcao(L, pulso, polo, mao_dir, palma, ombro_sobe=1.5, ombro_frente=0.0, pron_max=85.0, mao_k=1.0, iter=3):
    sx = 1 if L == "Left" else -1
    alvo = pulso.copy(); pron = 0.0
    for _ in range(iter):
        bpy.context.view_layer.update()
        vs = cab_rest(f"{L}Arm") - cab_rest(f"{L}Shoulder")
        vs = Matrix.Rotation(math.radians(ombro_frente * sx), 3, 'Z') @ vs
        vs = Matrix.Rotation(math.radians(-ombro_sobe * sx), 3, 'Y') @ vs
        apontar(f"{L}Shoulder", vs); bpy.context.view_layer.update()
        om = cab(f"{L}Arm"); la = (cab_rest(f"{L}ForeArm") - cab_rest(f"{L}Arm")).length; lf = (cab_rest(f"{L}Hand") - cab_rest(f"{L}ForeArm")).length
        v = alvo - om; dd = min(v.length, (la + lf) * 0.999); u = v.normalized()
        ca = (la * la + dd * dd - lf * lf) / (2 * la * dd); sa = math.sqrt(max(0.0, 1 - ca * ca))
        p = (polo - u * polo.dot(u)).normalized(); cotov = om + la * (ca * u + sa * p)
        d = (cotov - om).normalized(); fd = (om + u * dd - cotov).normalized()
        dob = sx * d.cross(fd)
        apontar(f"{L}Arm", d)
        if dob.length > 1e-3: orientar(f"{L}ArmTwist", d, PALMA_R, dob)
        else: apontar(f"{L}ArmTwist", d)
        bpy.context.view_layer.update()
        n_b = ((mw @ PB[f"{L}ArmTwist"].matrix).to_3x3().normalized() @ rest_w(f"{L}ArmTwist").to_3x3().normalized().inverted()) @ PALMA_R
        n0 = d.rotation_difference(fd).to_matrix() @ n_b; n0 = (n0 - fd * n0.dot(fd)).normalized()
        pw = palma - fd * palma.dot(fd); pron = 0.0
        if pw.length > 1e-3:
            pw.normalize(); pron = math.degrees(n0.angle(pw)) * (1 if n0.cross(pw).dot(fd) > 0 else -1)
        pron = max(-pron_max, min(pron_max, pron))
        nf = Matrix.Rotation(math.radians(pron), 3, fd) @ n0
        orientar(f"{L}ForeArm", fd, PALMA_R, nf)
        hd = fd.lerp(mao_dir.normalized(), mao_k).normalized(); nh = fd.rotation_difference(hd).to_matrix() @ nf
        orientar(f"{L}Hand", hd, PALMA_R, nh)
        bpy.context.view_layer.update()
        alvo = alvo + (pulso - cab(f"{L}Hand"))
    return pron


def giro_entre(pai, filho):
    """giro (graus) do filho em torno do próprio eixo em relação ao pai (0 = só dobra)"""
    mp = PB[pai].matrix.to_3x3().normalized(); mf = PB[filho].matrix.to_3x3().normalized()
    rp = R.data.bones[pai].matrix_local.to_3x3().normalized(); rf = R.data.bones[filho].matrix_local.to_3x3().normalized()
    xr = mp @ rp.inverted() @ rf @ Vector((1, 0, 0)); yr = mp @ rp.inverted() @ rf @ Vector((0, 1, 0))
    yf = mf @ Vector((0, 1, 0)); xf = mf @ Vector((1, 0, 0)); xs = yr.rotation_difference(yf).to_matrix() @ xr
    return math.degrees(xs.angle(xf))


# ---------------- dedos (11/10): ossos <L>Hand{Thumb,Index,Middle,Ring,Pinky}{1,2,3} medidos na malha (passo_dedos.py)
DEDOS = ("Thumb", "Index", "Middle", "Ring", "Pinky")


def _palma_rest(L):
    """centro da palma (armadura, repouso) e normal da palma (T: para baixo)"""
    bases = [R.data.bones[f"{L}Hand{d}1"].head_local for d in DEDOS[1:]]
    c = sum(bases, Vector()) / len(bases)
    pulso = R.data.bones[f"{L}Hand"].head_local
    return (c + pulso) * 0.5, (mw.inverted().to_3x3() @ Vector((0, 0, -1))).normalized()


def eixo_dobra(L, dd, k):
    """eixo (armadura, repouso) em que a junta k do dedo dd dobra para a palma"""
    b = R.data.bones[f"{L}Hand{dd}{k + 1}"]
    yb = (b.matrix_local.to_3x3() @ Vector((0, 1, 0))).normalized()
    cpal, npal = _palma_rest(L)
    if dd == "Thumb":                                         # polegar fecha cruzando a palma, para o centro dela
        alvo = (cpal + npal * 0.03) - b.head_local
        return yb.cross(alvo).normalized()
    return yb.cross(npal).normalized()


def dobrar_dedos(L, curvas, abre=None):
    """curvas = {dedo: (g1, g2, g3)} graus de dobra para a palma em cada junta (relativos ao osso pai)."""
    for dd, angs in curvas.items():
        for k, a in enumerate(angs[:3]):
            n = f"{L}Hand{dd}{k + 1}"
            if n not in PB: continue
            b = R.data.bones[n]
            eixo_l = b.matrix_local.to_3x3().inverted() @ eixo_dobra(L, dd, k)
            q = Quaternion(eixo_l, math.radians(a))
            if dd == "Thumb" and k == 0 and len(angs) > 3:                 # oposição: a base do polegar gira para baixo da palma
                fd = (R.data.bones[f"{L}HandMiddle1"].tail_local - R.data.bones[f"{L}HandMiddle1"].head_local).normalized()
                q = Quaternion(b.matrix_local.to_3x3().inverted() @ fd, math.radians(angs[3])) @ q
            PB[n].rotation_quaternion = q


def _dist_reta(p, a, u):
    v = p - a; return (v - u * v.dot(u)).length


def pegada_cilindro(L):
    """cilindro de pegada no repouso (armadura): ponto na base dos dedos, eixo de lado a lado da mão (indicador→mindinho)"""
    cpal, npal = _palma_rest(L)
    mcp = [R.data.bones[f"{L}Hand{d}1"].head_local for d in DEDOS[1:]]
    a = sum(mcp, Vector()) / 4
    fdir = (R.data.bones[f"{L}HandMiddle1"].tail_local - R.data.bones[f"{L}HandMiddle1"].head_local).normalized()
    fdir = (fdir - npal * fdir.dot(npal)).normalized()
    u = npal.cross(fdir).normalized()                                      # de lado a lado, perpendicular aos dedos
    return a, u, npal, fdir


def curvas_pegada(L, raio, folga=0.0085, maximo=None):
    """graus por junta para cada dedo fechar EM VOLTA de um cilindro de raio `raio` posto na base dos dedos (como o envolver
    do jogador): cada dedo fecha até a linha dos ossos chegar a raio+folga (espessura do dedo) do eixo; calculado no repouso."""
    zera(); bpy.context.view_layer.update()
    a0, u, npal, fdir = pegada_cilindro(L)
    a = a0 + npal * (raio + folga) + fdir * 0.008                       # eixo na dobra da base dos dedos
    MAX = maximo or {"Thumb": (40, 35, 35), "Index": (70, 90, 50), "Middle": (72, 92, 50), "Ring": (74, 92, 50), "Pinky": (76, 92, 50)}
    res = {}
    for dd in DEDOS:
        A = MAX[dd]; t_ok = 0.0                                             # as 3 juntas fecham juntas, na proporção natural
        a_d = R.data.bones[f"{L}Hand{dd}1"].head_local + npal * (raio + folga) + fdir * 0.008 if dd != "Thumb" else a   # dobra da base DESTE dedo
        for i in range(1, 101):
            t = i / 100.0
            dobrar_dedos(L, {dd: tuple(t * x for x in A)}); bpy.context.view_layer.update()
            pts = []
            for j in (1, 2):                                                # 2ª e 3ª falanges (a 1ª fica apoiada no eixo)
                pb = PB[f"{L}Hand{dd}{j + 1}"]
                for f in (0.35, 0.7, 1.0): pts.append(pb.head + (pb.tail - pb.head) * f)
            if min(_dist_reta(p, a_d, u) for p in pts) < raio + folga: break
            t_ok = t
        res[dd] = tuple(t_ok * x for x in A)
        dobrar_dedos(L, {dd: (0, 0, 0)})
    bpy.context.view_layer.update()
    return res, (a - R.data.bones[f"{L}Hand"].head_local)                # curvas e vetor pulso→eixo (armadura, repouso)


def pulso_para_eixo(L, ponto_eixo_w, v_rest):
    """pulso (mundo) para que o eixo da pegada caia em ponto_eixo_w, com a mão na orientação atual"""
    bpy.context.view_layer.update()
    Rm = (mw @ PB[f"{L}Hand"].matrix).to_3x3().normalized() @ (mw @ R.data.bones[f"{L}Hand"].matrix_local).to_3x3().normalized().inverted()
    return ponto_eixo_w - Rm @ (mw.to_3x3() @ v_rest)


def curvas_pegada_malha(L, raio, curvas, desce=None, avanca=0.012):
    """Pegada natural `curvas` (as 3 juntas na proporção natural) corrigida pela PELE, como o fechar_na_manopla do jogador:
    no repouso, eixo de lado a lado da mão, `avanca` à frente da base dos dedos e `desce` para o lado da palma — o menor em
    que nenhuma pele da mão ABERTA fica a menos de 0,5 mm do cilindro; fecha nas `curvas` e abre 2° por vez só a falange cuja
    pele entra no cilindro (da ponta para a base). Devolve curvas, vetor pulso→eixo (repouso), menor folga e `desce`."""
    zera(); bpy.context.view_layer.update()
    a0, u, npal, fdir = pegada_cilindro(L)
    uw = np.array((mw.to_3x3() @ u).normalized())
    g = _grupos(); dom = g["dom"]
    mao = np.nonzero(np.array([x.startswith(f"{L}Hand") for x in dom]))[0]
    def dist(pts, aw):
        v = pts - aw; return np.linalg.norm(v - np.outer(v @ uw, uw), axis=1), np.abs(v @ uw)
    co, _ = malha_atual()
    if desce is None:
        for s_ in np.arange(raio, raio + 0.08, 0.0005):
            aw = np.array(mw @ (a0 + npal * s_ + fdir * avanca)); d, lado = dist(co[mao], aw)
            if float(d[lado < 0.07].min()) >= raio + 0.0005: desce = s_; break
    a = a0 + npal * desce + fdir * avanca; aw = np.array(mw @ a)
    ang = {dd: list(curvas[dd]) for dd in DEDOS}
    FAL = {(dd, k): np.nonzero(dom == f"{L}Hand{dd}{k + 1}")[0] for dd in DEDOS for k in range(3)}
    for _ in range(40):
        for dd in DEDOS: dobrar_dedos(L, {dd: tuple(ang[dd])})
        co, _ = malha_atual(); ruins = []
        for (dd, k), ids in FAL.items():
            if len(ids) == 0: continue
            d, lado = dist(co[ids], aw)
            if float(d.min()) < raio + 0.0003: ruins.append((dd, k))
        if not ruins: break
        for dd, k in ruins: ang[dd][k] = max(0.0, ang[dd][k] - 2.0)
    co, _ = malha_atual(); d, lado = dist(co[mao], aw); folga = float(d[lado < 0.07].min()) - raio
    zera(); bpy.context.view_layer.update()
    return {dd: tuple(v) for dd, v in ang.items()}, (a - R.data.bones[f"{L}Hand"].head_local), folga, desce


def curvas_contorno(L, raio, desce, avanca, grossura=0.0135, grossura_pol=0.0125):
    """Dedos CONTORNANDO um cilindro (como o fechar_na_manopla do jogador): no repouso, eixo de lado a lado da mão; cada
    falange dobra até a junta seguinte (ou a ponta) ficar a raio+grossura do eixo — a linha do osso faz um arco em volta.
    Polegar: fecha por baixo até a ponta ficar a raio+grossura_pol."""
    zera(); bpy.context.view_layer.update()
    a0, u, npal, fdir = pegada_cilindro(L)
    a = mw @ (a0 + npal * desce + fdir * avanca); uw = (mw.to_3x3() @ u).normalized()
    res = {}
    for dd in DEDOS:
        alvo = raio + (grossura_pol if dd == "Thumb" else grossura)
        ang = [0.0, 0.0, 0.0]
        for k in range(3):
            melhor = (9.0, 0.0)
            for gr in range(0, 116, 1):
                ang[k] = gr; dobrar_dedos(L, {dd: tuple(ang)}); bpy.context.view_layer.update()
                pb = PB[f"{L}Hand{dd}{k + 1}"]; p = mw @ pb.tail
                e = abs(_dist_reta(p, a, uw) - alvo)
                if e < melhor[0] - 1e-5: melhor = (e, gr)
            ang[k] = melhor[1]
        dobrar_dedos(L, {dd: tuple(ang)}); res[dd] = tuple(ang)
    zera(); bpy.context.view_layer.update()
    return res


def pegada_arco(L, raio, grossura=0.0135, grossura_pol=0.0125, fecha_pol=0.8):
    """Dedos em ARCO em volta de um cilindro de raio `raio`: a linha dos ossos de cada dedo é uma sequência de cordas de um
    círculo de raio ρ = raio + grossura (espessura do dedo) centrado sob a base DESSE dedo → junta k dobra
    asin(ℓ(k−1)/2ρ) + asin(ℓk/2ρ) (a 1ª, só a sua metade). O eixo do cilindro segue as bases dos dedos (de lado a lado, como
    na mão de verdade, em diagonal). Devolve curvas, eixo u (repouso, armadura), normal da palma e vetor pulso→eixo."""
    zera(); bpy.context.view_layer.update()
    cpal, npal = _palma_rest(L)
    res = {}
    for dd in DEDOS:
        rho = raio + (grossura_pol if dd == "Thumb" else grossura)
        ls = [R.data.bones[f"{L}Hand{dd}{k}"].length for k in (1, 2, 3)]
        meio = [math.degrees(math.asin(min(1.0, l / (2 * rho)))) for l in ls]
        ang = (meio[0], meio[0] + meio[1], meio[1] + meio[2])
        if dd == "Thumb": ang = tuple(fecha_pol * x for x in ang)
        res[dd] = ang
    mcp = {d: R.data.bones[f"{L}Hand{d}1"].head_local for d in DEDOS[1:]}
    u = (mcp["Pinky"] - mcp["Index"]); u = (u - npal * u.dot(npal)).normalized()
    rho = raio + grossura
    centro = (mcp["Middle"] + mcp["Ring"]) * 0.5 + npal * rho
    return res, u, npal, centro - R.data.bones[f"{L}Hand"].head_local, centro


def pele_no_cilindro(L, centro_w, u_w, raio):
    """menor distância (m) da pele de cada falange/palma ao cilindro (negativo = dentro)"""
    g = _grupos(); dom = g["dom"]; co, _ = malha_atual()
    c = np.array(centro_w); uu = np.array(u_w); out = {}
    for nome in sorted(set(x for x in dom if x.startswith(L + "Hand"))):
        ids = np.nonzero(dom == nome)[0]; v = co[ids] - c; d = np.linalg.norm(v - np.outer(v @ uu, uu), axis=1); m = np.abs(v @ uu) < 0.08
        if m.any(): out[nome.replace(L + "Hand", "") or "palma"] = float(d[m].min()) - raio
    return out


def pegada_contorno(L, raio, grossura=0.0135, grossura_pol=0.0125, recuo=0.0, extra=0.003):
    """Eixo do cilindro sob a linha indicador→mindinho (em diagonal na palma, como na mão de verdade), a raio+grossura da
    base mais funda; cada falange dobra até a junta seguinte ficar no círculo raio+grossura, sem a linha do osso entrar nele
    (dedos com a base mais à frente seguem retos um pouco e depois contornam). Devolve curvas, u, npal, vetor pulso→eixo."""
    zera(); bpy.context.view_layer.update()
    cpal, npal = _palma_rest(L)
    mcp = {d: R.data.bones[f"{L}Hand{d}1"].head_local for d in DEDOS[1:]}
    u = mcp["Pinky"] - mcp["Index"]; u = (u - npal * u.dot(npal)).normalized()
    rho = raio + grossura + extra
    base = (mcp["Index"] + mcp["Pinky"]) * 0.5
    fdir = npal.cross(u).normalized()
    if fdir.dot(R.data.bones[f"{L}HandMiddle1"].tail_local - mcp["Middle"]) < 0: fdir = -fdir
    centro = base + npal * rho - fdir * recuo
    a = mw @ centro; uw = (mw.to_3x3() @ u).normalized()
    res = {}
    for dd in DEDOS[1:]:
        alvo = raio + grossura
        ang = [0.0, 0.0, 0.0]
        for k in range(3):
            melhor = None
            for gr in range(0, 111, 1):
                ang[k] = gr; dobrar_dedos(L, {dd: tuple(ang)}); bpy.context.view_layer.update()
                pb = PB[f"{L}Hand{dd}{k + 1}"]; h, t = mw @ pb.head, mw @ pb.tail
                dm = min(_dist_reta(h + (t - h) * f, a, uw) for f in (0.25, 0.5, 0.75, 1.0))
                if dm < alvo - 0.0015: break                                      # a linha do osso não entra no círculo
                e = abs(_dist_reta(t, a, uw) - alvo)
                if melhor is None or e < melhor[0]: melhor = (e, gr)
            ang[k] = melhor[1] if melhor else 0.0
        dobrar_dedos(L, {dd: tuple(ang)}); res[dd] = tuple(ang)
    # polegar: abre/fecha a base (−40..60°) e dobra as outras duas até a ponta encostar do outro lado (como o do jogador)
    alvo = raio + grossura_pol; melhor = None
    npw = (mw.to_3x3() @ npal).normalized(); fdw = (mw.to_3x3() @ fdir).normalized()
    T_pol = a + (npw * 0.75 - fdw * 0.66).normalized() * alvo - uw * 0.015   # ponta do polegar: embaixo/atrás da manopla, perto do indicador
    for op in range(-90, 91, 10):
      for a1 in range(-30, 61, 6):
        for a2 in range(0, 81, 8):
            dobrar_dedos(L, {"Thumb": (a1, a2, a2 * 0.8, op)}); bpy.context.view_layer.update()
            pts = []
            for k in (1, 2, 3):
                pb = PB[f"{L}HandThumb{k}"]; h, t = mw @ pb.head, mw @ pb.tail
                pts += [h + (t - h) * f for f in (0.0, 0.5, 1.0)]
            if min(_dist_reta(q, a, uw) for q in pts) < alvo - 0.0015: continue
            e = (pts[-1] - T_pol).length + 0.3 * abs(_dist_reta(pts[-1], a, uw) - alvo)
            if melhor is None or e < melhor[0]: melhor = (e, a1, a2, op)
    res["Thumb"] = (melhor[1], melhor[2], melhor[2] * 0.8, melhor[3]) if melhor else (0, 0, 0, 0)
    print(L, "polegar: ponta a %.1f mm do alvo" % (1000 * melhor[0]) if melhor else "polegar sem solução")
    # pela PELE (como o jogador): abre 1° por vez só a falange cuja pele entra no cilindro
    for dd in DEDOS: dobrar_dedos(L, {dd: res[dd]})
    g_ = _grupos(); dom_ = g_["dom"]; c_ = np.array(a); u_ = np.array(uw)
    FAL = {(dd, k): np.nonzero(dom_ == f"{L}Hand{dd}{k + 1}")[0] for dd in DEDOS for k in range(3)}
    for _ in range(25):
        co_, _n = malha_atual(); ruins = []
        for (dd, k), ids in FAL.items():
            if len(ids) == 0: continue
            v = co_[ids] - c_; d = np.linalg.norm(v - np.outer(v @ u_, u_), axis=1)
            if float(d.min()) < raio + 0.0002: ruins.append((dd, k))
        if not ruins: break
        for dd, k in ruins:
            r_ = list(res[dd]); r_[k] = r_[k] - 1.0 if r_[k] > 0 else r_[k] + 1.0; res[dd] = tuple(r_)
            dobrar_dedos(L, {dd: res[dd]})
    zera(); bpy.context.view_layer.update()
    return res, u, npal, centro - R.data.bones[f"{L}Hand"].head_local, centro


def mao_no_eixo(L, centro_rest, u_rest, npal_rest, eixo_c, eixo_u, palma_para, polo, ombro_sobe=1.5, iter=4):
    """Põe a mão de modo que o eixo da pegada (centro_rest, u_rest no repouso) caia exatamente no eixo do objeto
    (eixo_c, eixo_u no mundo), com a palma virada para `palma_para`. O braço vem por braco_torcao (antebraço prona para a
    palma) e a mão é posta na rotação exata. Devolve o erro (m) do centro da pegada e o giro mão×antebraço (graus)."""
    sx = 1 if L == "Left" else -1
    ur = (mw.to_3x3() @ u_rest).normalized(); nr = (mw.to_3x3() @ npal_rest).normalized()
    ut = eixo_u.normalized()
    nt = (palma_para - ut * palma_para.dot(ut)).normalized()
    def base(a, b):
        c = a.cross(b); return Matrix((a, b, c)).transposed()
    Rh = base(ut, nt) @ base(ur, (nr - ur * nr.dot(ur)).normalized()).inverted()
    Rw = (mw @ R.data.bones[f"{L}Hand"].matrix_local).to_3x3().normalized()
    hd = (Rh @ (Rw @ Vector((0, 1, 0)))).normalized(); pal = (Rh @ (mw.to_3x3() @ PALMA_R)).normalized()
    v_rest = mw.to_3x3() @ (centro_rest - R.data.bones[f"{L}Hand"].head_local)
    pulso = eixo_c - Rh @ v_rest
    for _ in range(iter):
        braco_torcao(L, pulso, polo, hd, pal, ombro_sobe=ombro_sobe)
        orientar(f"{L}Hand", hd, PALMA_R, pal); bpy.context.view_layer.update()
        c_atual = cab(f"{L}Hand") + Rh @ v_rest
        erro = (c_atual - eixo_c) - ut * (c_atual - eixo_c).dot(ut)
        pulso = pulso - erro
    return erro.length, giro_entre(f"{L}ForeArm", f"{L}Hand")
