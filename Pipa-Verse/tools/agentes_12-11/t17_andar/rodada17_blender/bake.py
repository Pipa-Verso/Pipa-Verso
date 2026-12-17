exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/base.py", encoding="utf-8").read())
sc.render.fps = 30
CLIPES = ['cadeira_sentar','cadeira_sentado','cadeira_levantar','pegar_chao','reacao_cambalear','reacao_cair','reacao_levantar']
res = {}
for n in CLIPES:
    F = bpy.data.objects['FBX_' + n]; a0, a1 = map(int, F.animation_data.action.frame_range)
    Q = [(f - a0, matrizes(F, f)) for f in range(a0, a1 + 1)]
    gravar_acao(n + '_ANTES', Q)
    # confere: Genies com a ação nova × FBX
    G.animation_data.action = bpy.data.actions[n + '_ANTES']; pior = 0
    for f, Ms in Q[::5] + [Q[-1]]:
        sc.frame_set(f); bpy.context.view_layer.update()
        for pb in G.pose.bones:
            M = G.matrix_world @ pb.matrix; pior = max(pior, (M.translation - Ms[pb.name].translation).length, max(abs(M[i][j] - Ms[pb.name][i][j]) for i in range(3) for j in range(3)) * 0.1)
    res[n] = dict(quadros=(0, a1 - a0), dif_max_mm=round(pior * 1000, 3))
result = res
