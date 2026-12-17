# 17/10/2026 — Grinds com pernas perfeitas: o corpo de equilíbrio do Skater XL tira os pés do shape (50-50, 5-0, nosegrind,
# crooked, feeble, smith). Aqui: quadril + pernas + pés = andar APROVADO (pés colados, biomecânica ok); coluna, braços e cabeça =
# clipe do grind (mn_<x>, braços já dentro da lei) → o corpo se equilibra como no jogo. O shape = shape do andar com o giro real
# do grind (diferença entre o shape do clipe e o do andar), girando no truck que apoia (trás: 5-0/feeble/smith; frente:
# nosegrind/crooked). Depois o colar_pes assenta os pés no shape inclinado e confere tudo.
# Uso: GRINDS_M = {"mn_5050": "trucks", ...} → exec
import bpy, math
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0']); SK_C = Vector((-0.079, -0.023, 0.0))
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
PERNAS = {'Hips'} | {l + b for l in ('Left', 'Right') for b in ('UpLeg', 'Leg', 'Foot', 'ToeBase', 'Toe_End')}
PERNAS |= {pb.name for pb in P if any(pb.name.startswith(l + x) for l in ('Left', 'Right') for x in ('UpLeg', 'Leg', 'Foot', 'Toe'))}
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
ANDAR_ATE = globals().get('ANDAR_ATE', {})   # trecho do andar usado (vai e volta), por grind
andar = bpy.data.actions['xl_andar_APROVADA']; andar_sk = bpy.data.actions['xl_andar_APROVADA_skate']; NA = int(andar.frame_range[1])
for nome, apoio in GRINDS_M.items():
    base = bpy.data.actions.get(nome + "_XL") or bpy.data.actions[nome]
    if not bpy.data.actions.get(nome + "_XL"):                                  # guarda o clipe convertido do jogo (braços já na lei, antes da colagem)
        fonte = nome + "_ANTES_PES" if bpy.data.actions.get(nome + "_ANTES_PES") else nome
        for suf in ("", "_skate"):
            c = bpy.data.actions[fonte + suf].copy(); c.name = nome + "_XL" + suf; c.use_fake_user = True
        base = bpy.data.actions[nome + "_XL"]
    bsk = bpy.data.actions[nome + "_XL_skate"]; N = int(base.frame_range[1]) + 1
    # giro do grind: shape do clipe × shape do andar (quadro 0 de cada)
    G.animation_data.action = andar; SK.animation_data.action = andar_sk; sc.frame_set(0); upd(); Ra = (SK.matrix_world @ M0.inverted()).to_3x3().normalized()
    SK.animation_data.action = bsk; sc.frame_set(0); upd(); Rg = (SK.matrix_world @ M0.inverted()).to_3x3().normalized()
    Rdif = Rg @ Ra.inverted()
    quadros = []
    for f in range(N):
        G.animation_data.action = base; sc.frame_set(f); upd()
        cima = {n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS if n not in PERNAS}
        G.animation_data.action = andar; SK.animation_data.action = andar_sk; fa = (f % NA) if not ANDAR_ATE.get(nome) else (lambda k, m: k if k < m else 2 * (m - 1) - k)(f % (2 * (ANDAR_ATE[nome] - 1)), ANDAR_ATE[nome]); sc.frame_set(fa); upd()
        for n, (lo, ro) in cima.items(): P[n].location, P[n].rotation_quaternion = lo, ro
        upd()
        T = SK.matrix_world @ M0.inverted(); c = T @ SK_C; F = (T.to_3x3().normalized() @ Vector((0, -1, 0))).normalized()
        # gira em volta do PÉ que apoia (sola do pé de trás no 5-0/smith/feeble, do pé da frente no nosegrind/crooked): esse pé
        # continua exatamente no shape; no grind o shape está no trilho, então o tail/nose pode descer abaixo da linha do trilho
        pe = 'Right' if apoio == "tras" else 'Left' if apoio == "frente" else None
        # giro de lado (em volta da vertical) = o CORPO TODO gira junto com o shape, no centro do shape; só a inclinação
        # (frente/lado) gira o shape em volta do pé que apoia
        fq = Rdif.to_quaternion(); tw = Quaternion((fq.w, 0.0, 0.0, fq.z)).normalized(); tilt = fq @ tw.inverted()
        if nome in globals().get('INVERTER', ()): tilt = tilt.inverted()          # clipe com a inclinação ao contrário (nose manual)
        Y = Matrix.Translation(c) @ tw.to_matrix().to_4x4() @ Matrix.Translation(-c)
        mh = W.inverted() @ Y @ W @ P['Hips'].matrix; P['Hips'].matrix = mh; upd()
        Msk = Y @ SK.matrix_world
        piv = (PH(pe + 'Foot') - UP * ANK0[pe]) if pe else Y @ c
        Msk = Matrix.Translation(piv) @ tilt.to_matrix().to_4x4() @ Matrix.Translation(-piv) @ Msk
        quadros.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, Msk))
    for suf in ("", "_skate"):
        if bpy.data.actions.get(nome + suf): bpy.data.actions.remove(bpy.data.actions[nome + suf])
    for suf in ("_ANTES_PES", "_ANTES_PES_skate"):
        if bpy.data.actions.get(nome + suf): bpy.data.actions.remove(bpy.data.actions[nome + suf])
    a = bpy.data.actions.new(nome); a.use_fake_user = True; G.animation_data.action = a
    b = bpy.data.actions.new(nome + "_skate"); b.use_fake_user = True; SK.animation_data.action = b
    for f, (pose, Msk) in enumerate(quadros):
        for n in OSSOS:
            P[n].location, P[n].rotation_quaternion = pose[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
        SK.matrix_world = Msk; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    print("mesclado", nome, N, "q | giro do grind", round(math.degrees(Rdif.to_quaternion().angle), 1), "°")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
