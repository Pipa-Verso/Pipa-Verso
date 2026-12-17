# 18/10/2026 — SMITH / FEEBLE / CROOKED com o shape na posição de verdade (os clipes antigos tinham o shape reto: smith e feeble
# eram um 5-0, e o crooked enfiava o nose no ferro). A partir do clipe conferido do 5-0 (smith/feeble) ou do nosegrind (crooked):
#  • o shape gira em volta do truck que grinda: nose para baixo (GAMA), deitado para o lado (BETA) e virado para o lado (ALFA);
#    smith = truck da frente cai do lado dos DEDOS (o lado de onde ele veio); feeble = passa por cima do ferro para o lado do
#    CALCANHAR; crooked = nose virado para o lado dos dedos, borda do nose encostando no ferro;
#  • cada pé continua no mesmo lugar DO SHAPE (posição e giro relativos), por IK; se a perna não alcança, o quadril desce;
#  • sola encostada (malha, 1 mm), sem entrar; perna nunca cruzando o shape/rodas; giro do pé ≤ 28°.
# Uso: GL = [(nome, base, 'tras'|'frente', ALFA, BETA, GAMA, LADO)] → exec   (graus; LADO +1 dedos, −1 calcanhar)
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0); upd()
MS = [o for o in SK.children_recursive if o.type == 'MESH']
HF, HB = Vector((-0.079, -0.230, 0.012)), Vector((-0.079, 0.214, 0.012))
GL = globals().get("GL") or [("mn_smith", "mn_5_0", 'tras', 16.0, 14.0, 26.0, +1), ("mn_feeble", "mn_5_0", 'tras', 16.0, 14.0, 26.0, -1),
                             ("mn_crooked", "mn_nosegrind", 'frente', 22.0, 12.0, 6.0, +1)]
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]


def rodas_x():
    x = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
    for o in MS[1:]: x += [k for k in corpo_x_obj(o) if k.startswith('perna')]
    return x


def folga_l(l, nrm):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None; sobre = 0
    for i in _PE[l]:
        v = vs[i]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
        if h[0] is None: continue
        sobre += 1; d = (v - h[0]).dot(nrm); menor = d if menor is None or d < menor else menor
    return menor if sobre >= 10 else None


for nome, base, piv, ALFA, BETA, GAMA, LADO in GL:
    a = bpy.data.actions[base]; b = bpy.data.actions[base + "_skate"]; N = int(a.frame_range[1]) + 1
    G.animation_data.action = a; SK.animation_data.action = b; sc.frame_set(0); upd()
    quadros = []; falta_max = 0.0; desceu = 0.0; avisos = []
    for f in range(N):
        G.animation_data.action = a; SK.animation_data.action = b; sc.frame_set(f); upd()
        Msk = SK.matrix_world.copy(); T = Msk @ M0.inverted(); R3 = T.to_3x3().normalized()
        Fd = (R3 @ Vector((0, -1, 0))).normalized(); Fh = Vector((Fd.x, Fd.y, 0)).normalized(); Ld = Fh.cross(UP).normalized()   # Ld = lado dos dedos
        pv = T @ (HB if piv == 'tras' else HF)
        lado = Ld * LADO
        # 1) nose para baixo (em volta do eixo lateral do shape, no truck)
        Rl = R3 @ Vector((1, 0, 0))
        def gir(M, eixo, ang): return Matrix.Translation(pv) @ Matrix.Rotation(ang, 4, eixo) @ Matrix.Translation(-pv) @ M
        M1 = None
        for sg in (1, -1):
            Mt_ = gir(Msk, Rl, math.radians(sg * GAMA)); nose = (Mt_ @ M0.inverted()) @ Vector((-0.079, -0.429, 0.05))
            if nose.z < (T @ Vector((-0.079, -0.429, 0.05))).z: M1 = Mt_; break
        # 2) deitado para o lado (a borda do lado escolhido desce), em volta do comprimento do shape
        F1 = ((M1 @ M0.inverted()).to_3x3().normalized() @ Vector((0, -1, 0))).normalized(); M2 = None
        for sg in (1, -1):
            Mt_ = gir(M1, F1, math.radians(sg * BETA)); Tq = Mt_ @ M0.inverted()
            e1 = Tq @ Vector((0.009, 0.0, 0.05)); e2 = Tq @ Vector((-0.167, 0.0, 0.05))
            borda_lado = e1 if (e1 - e2).dot(lado) > 0 else e2; outra = e2 if borda_lado is e1 else e1
            if borda_lado.z < outra.z: M2 = Mt_; break
        # 3) virado para o lado (o nose vai para o lado escolhido), em volta da vertical no truck
        M3 = None
        for sg in (1, -1):
            Mt_ = gir(M2, Vector((0, 0, 1)), math.radians(sg * ALFA)); nose = (Mt_ @ M0.inverted()) @ Vector((-0.079, -0.429, 0.05))
            if (nose - pv).dot(lado) > 0: M3 = Mt_; break
        # pés: mesma posição/giro no shape
        Tn = M3 @ M0.inverted(); rel = {l: T.inverted() @ (W @ P[l + 'Foot'].matrix) for l in ('Left', 'Right')}
        SK.matrix_world = M3; upd(); nrm = normal_shape()
        alvo = {l: Tn @ rel[l] for l in rel}
        for it in range(10):
            pior = 0.0
            for l in ('Left', 'Right'):
                Mf = alvo[l]; ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', Mf.translation, polo(l)); manter_pe(l, Mf.to_3x3().normalized())
                pior = max(pior, (PH(l + 'Foot') - Mf.translation).length)
            if pior <= 0.002: break
            mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (pior + 0.002)); P['Hips'].matrix = mh; upd(); desceu = max(desceu, (it + 1) * 0.0)
        falta_max = max(falta_max, pior)
        for l in ('Left', 'Right'):                                         # sola encostada a 1 mm (malha)
            for _ in range(4):
                g = folga_l(l, nrm)
                if g is None or abs(g - 0.001) < 0.0007: break
                pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
            limitar_inversao(l)
        for _ in range(40):
            xs = rodas_x()
            if not xs: break
            for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + nrm * 0.001)
        quadros.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, M3.copy()))
    for x in (nome, nome + "_skate"):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    na = bpy.data.actions.new(nome); na.use_fake_user = True; G.animation_data.action = na
    nb = bpy.data.actions.new(nome + "_skate"); nb.use_fake_user = True; SK.animation_data.action = nb
    for f, (pose, M) in enumerate(quadros):
        for n in OSSOS:
            P[n].location, P[n].rotation_quaternion = pose[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
        SK.matrix_world = M; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    print(f"GERAR {nome} (de {base}): {N} q | pé até o alvo no shape ≤ {falta_max * 1000:.1f} mm")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
