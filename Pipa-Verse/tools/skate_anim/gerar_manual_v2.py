# 18/10/2026 — MANUAL e NOSE MANUAL com o shape ANIMADO (Eduardo: "o skate não tá animado" — o shape ficava parado em 12,7°/7,4°).
# Equilíbrio de verdade: o shape gira na roda que está no chão (trás no manual, frente no nose manual) e a ponta solta sobe/desce
# conforme o peso: quadril para o lado da roda que apoia → a ponta solta SOBE; para o outro lado → desce (K graus por metro, máx.
# ~4°) + uma oscilação lenta de 1,5° (laço de 90 quadros). O nose manual do clipe quase não mexia o corpo (±2 mm): ganha o
# balanço do quadril (±4 cm, laço) com o tronco compensando. Pés colados no shape em todo quadro (mesmo lugar do clipe); o
# vértice mais baixo da malha do shape fica no chão; a perna não alcança → o quadril desce.
# Grava mn_manual / mn_nose_manual (+ _skate) no lugar das antigas (backup: skate_genies_26_APROVADAS_2026-10-18.blend).
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0); upd()
MS = [o for o in SK.children_recursive if o.type == 'MESH']
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
MAX_GRAU = 4.0; OSC = 1.5


def verts():
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in MS:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world; out += [M @ v.co for v in me.vertices]; ev.to_mesh_clear()
    return out


for base, nariz in (("mn_manual", False), ("mn_nose_manual", True)):
    a = bpy.data.actions[base]; b = bpy.data.actions[base + "_skate"]; N = int(a.frame_range[1]) + 1
    G.animation_data.action = a; SK.animation_data.action = b; sc.frame_set(0); upd()
    M00 = SK.matrix_world.copy(); T00 = M00 @ M0.inverted(); R00 = T00.to_3x3().normalized()
    F0 = (R00 @ Vector((0, -1, 0))).normalized(); L0 = (R00 @ Vector((1, 0, 0))).normalized(); Fh = Vector((F0.x, F0.y, 0)).normalized()
    VL = [M00.inverted() @ v for v in verts()]
    # roda que apoia: vértice mais baixo (trás no manual, frente no nose manual)
    piv_l = min(VL, key=lambda v: (M00 @ v).z)
    ponta = Vector((-0.079, 0.383 if nariz else -0.429, 0.05))                 # ponta solta (tail no nose manual, nose no manual)
    # sentido do giro que SOBE a ponta solta
    def girar(M, ang):
        p = M @ piv_l; return Matrix.Translation(p) @ Matrix.Rotation(ang, 4, L0) @ Matrix.Translation(-p) @ M
    sg = 1 if ((girar(M00, 0.05) @ M0.inverted()) @ ponta).z > (T00 @ ponta).z else -1
    # quadril e pés do clipe
    hF = []; rel = []; hips = []
    for f in range(N):
        sc.frame_set(f); upd(); Tf = SK.matrix_world @ M0.inverted()
        hF.append(PH('Hips').dot(Fh)); rel.append({l: Tf.inverted() @ (W @ P[l + 'Foot'].matrix) for l in ('Left', 'Right')})
    m = sum(hF) / N; dev = [h - m for h in hF]
    balanco = [0.0] * N
    if max(abs(d) for d in dev) < 0.01:                                       # corpo parado no clipe: ganha o balanço (laço)
        balanco = [0.04 * math.sin(2 * math.pi * f / 90.0) + 0.012 * math.sin(2 * math.pi * f / 30.0 + 0.7) for f in range(N)]
        dev = [d + bb for d, bb in zip(dev, balanco)]
    K = min(MAX_GRAU / max(1e-6, max(abs(d) for d in dev)), 120.0)
    lado_apoio = 1 if nariz else -1                                           # quadril indo para a roda que apoia → ponta solta sobe
    dth = [lado_apoio * K * d + OSC * math.sin(2 * math.pi * f / 90.0 + 1.3) for f, d in enumerate(dev)]
    quadros = []; desce = 0.0
    for f in range(N):
        G.animation_data.action = a; SK.animation_data.action = b; sc.frame_set(f); upd()
        if balanco[f]:                                                         # quadril balança (tronco compensa um pouco)
            mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (Fh * balanco[f]); P['Hips'].matrix = mh; upd()
            girar_em(P['Spine'], Wi.to_3x3() @ L0, rad(-sg * balanco[f] * 120.0))
        M = girar(M00, sg * rad(dth[f]))
        vs = [M @ v for v in VL]; M = Matrix.Translation(Vector((0, 0, CHAO + 0.0003 - min(v.z for v in vs)))) @ M
        SK.animation_data.action = None; SK.matrix_world = M; upd(); Tn = M @ M0.inverted()
        for it in range(10):
            pior = 0.0
            for l in ('Left', 'Right'):
                alvo = Tn @ rel[f][l]; ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo.translation, polo(l)); manter_pe(l, alvo.to_3x3().normalized())
                pior = max(pior, (PH(l + 'Foot') - alvo.translation).length)
            if pior <= 0.0015: break
            mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (pior + 0.001)); P['Hips'].matrix = mh; upd(); desce = max(desce, pior)
        quadros.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, M.copy()))
    for x in (base, base + "_skate"):
        bpy.data.actions.remove(bpy.data.actions[x])
    na = bpy.data.actions.new(base); na.use_fake_user = True; G.animation_data.action = na
    nb = bpy.data.actions.new(base + "_skate"); nb.use_fake_user = True; SK.animation_data.action = nb
    for f, (pose, M) in enumerate(quadros):
        for n in OSSOS:
            P[n].location, P[n].rotation_quaternion = pose[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
        SK.matrix_world = M; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    print(f"MANUAL {base}: {N} q | ponta solta varia {min(dth):+.1f}..{max(dth):+.1f}° em volta de {'tail' if nariz else 'nose'} | quadril balança ±{max(abs(x) for x in balanco) * 100:.1f} cm (extra) | quadril desceu até {desce * 1000:.0f} mm")
G.animation_data.action = None; SK.animation_data.action = None
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
