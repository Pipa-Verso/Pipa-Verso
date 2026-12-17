# 15/10/2026 — Demonstração no Blender da sequência do skate COMO VAI FICAR NO JOGO (mesma lógica do Skate.cs):
# andar → entra na remada → 2 remadas → sai → curva esq. → curva dir. → ollie (pop real até o q3; voo na física do jogo,
# g = 22, 0,35 m, com Pop q3→fim + Extend esticados no tempo do voo) → andar → frear. Transição de 0,2 s (6 q) entre clipes.
# O corpo é posto para o shape ficar no mesmo lugar (como no jogo, onde o shape é a referência); no ollie tudo sobe junto.
import bpy, math
from mathutils import Matrix, Vector, Quaternion
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene; P = G.pose.bones
M0 = Matrix(SK['SK_M0']); SK_C = Vector((-0.079, -0.023, 0.0))
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
G_JOGO = 22.0; ALT = 0.35; V0 = math.sqrt(2 * G_JOGO * ALT); T_VOO = 2 * V0 / G_JOGO; Q_POP = 3
n_ = lambda a: int(bpy.data.actions[a].frame_range[1])          # último quadro (laço: = primeiro)

seg = []                                                           # (ação, quadro fonte (float), dz extra)
def tocar(a, nq, laco=True):
    N = n_(a)
    for i in range(nq): seg.append((a, (i % N) if laco else min(i, N), 0.0))
tocar('xl_andar', 60); tocar('xl_remar_entra', n_('xl_remar_entra') + 1, False); tocar('xl_remar', 2 * n_('xl_remar'))
tocar('xl_remar_sai', n_('xl_remar_sai') + 1, False); tocar('xl_curva_esq', 60); tocar('xl_andar', 15); tocar('xl_curva_dir', 60)
tocar('xl_andar', 15)
for i in range(Q_POP + 1): seg.append(('xl_ollie_pop', i, None))          # dz None = shape preso no chão
nvoo = max(2, round(T_VOO * 30)); nPop = n_('xl_ollie_pop') - Q_POP; nAr = n_('xl_ollie_ar')
for i in range(1, nvoo + 1):
    t = i / 30.0; s = min(1.0, t / T_VOO) * (nPop + nAr); h = max(0.0, V0 * t - 0.5 * G_JOGO * t * t)
    seg.append(('xl_ollie_pop', Q_POP + s, ('voo', h)) if s < nPop else ('xl_ollie_ar', s - nPop, ('voo', h)))
tocar('xl_andar', 20); tocar('xl_frear', n_('xl_frear') + 1, False); tocar('xl_andar', 30)


def amostra(a, q):
    G.animation_data.action = bpy.data.actions[a]; SK.animation_data.action = bpy.data.actions[a + '_skate']
    sc.frame_set(int(q), subframe=q - int(q)); bpy.context.view_layer.update()
    T = SK.matrix_world @ M0.inverted()
    return {n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, P['Hips'].matrix.copy(), SK.matrix_world.copy(), T @ SK_C


BASE = None; quadros = []; ant = None; base_pop = None; dz_pop = 0.0
for k, (a, q, extra) in enumerate(seg):
    poses, hips, skm, c = amostra(a, q)
    if BASE is None: BASE = c.copy()
    if extra is None:                                              # pop antes de decolar: o shape fica no chão
        if base_pop is None: base_pop = c.copy()
        d = Vector((BASE.x - c.x, BASE.y - c.y, BASE.z - c.z)); dz_pop = d.z
    elif extra and extra[0] == 'voo':                              # voo: corpo no referencial do pop (q3) + altura da física
        d = Vector((BASE.x - base_pop.x, BASE.y - base_pop.y, dz_pop + extra[1]))
    else:
        base_pop = None; d = Vector((BASE.x - c.x, BASE.y - c.y, BASE.z - c.z))
    quadros.append([a, poses, Matrix.Translation(d) @ hips, Matrix.Translation(d) @ skm])

# transição de 6 quadros (0,2 s) entre clipes diferentes: rotações e quadril saem da pose anterior
for k in range(1, len(quadros)):
    if quadros[k][0] != quadros[k - 1][0] and not (quadros[k][0].startswith('xl_ollie') and quadros[k - 1][0].startswith('xl_ollie')):
        fim = quadros[k - 1]
        for i in range(6):
            if k + i >= len(quadros): break
            w = 1.0 - (i + 1) / 7.0; cur = quadros[k + i]
            for n in OSSOS:
                qa = fim[1][n][1]; qb = cur[1][n][1]
                cur[1][n] = (cur[1][n][0], qb.slerp(qa if qa.dot(qb) >= 0 else -qa, w))
            cur[2] = Matrix.Translation(cur[2].translation.lerp(fim[2].translation, w)) @ cur[2].to_3x3().to_4x4()

for nome in ('xl_demo', 'xl_demo_skate'):
    if bpy.data.actions.get(nome): bpy.data.actions.remove(bpy.data.actions[nome])
act = bpy.data.actions.new('xl_demo'); act.use_fake_user = True; G.animation_data.action = act
ask = bpy.data.actions.new('xl_demo_skate'); ask.use_fake_user = True; SK.animation_data.action = ask
for f, (a, poses, hips, skm) in enumerate(quadros):
    for n in OSSOS: P[n].location, P[n].rotation_quaternion = poses[n]
    bpy.context.view_layer.update(); P['Hips'].matrix = hips; bpy.context.view_layer.update()
    for n in OSSOS:
        P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
    SK.matrix_world = skm
    SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, len(quadros) - 1; sc.frame_set(0)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
print("demo", len(quadros), "quadros | voo", nvoo, "q | segmentos:", " ".join(sorted(set(s[0] for s in seg))))
