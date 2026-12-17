# t17 rodada17 — conferência de um clipe corrigido (NOME): chão (tênis do jogo/corpo/mãos × z=0), deslize, biomecânica e colisão
# membro × corpo em TODOS os quadros, ANTES × CHAO1611. Grava verif_<NOME>.json e devolve o resumo.
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/lib.py", encoding="utf-8").read())
import json
sc.render.fps = 30
D = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/"
N = NOME
out = {}
for suf in ('_ANTES', '_CHAO1611'):
    r = medir_acao(N + suf, guardar_tv=False)
    out[suf] = r
# biomecânica (repouso = pose zerada, ação desligada)
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read())
G.animation_data.action = None
for pb in G.pose.bones:
    pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.rotation_euler = (0, 0, 0); pb.scale = (1, 1, 1)
bpy.context.view_layer.update()
bio = Biomecanica(G)
for suf in ('_ANTES', '_CHAO1611'):
    pior, fora = bio.conferir_acao(N + suf)
    out[suf]['bio_fora'] = sorted({(k, ) for f, k, v, lim in fora})
    out[suf]['bio_fora_n'] = len(fora)
    out[suf]['bio_resumo'] = Biomecanica.resumo(pior, fora)
    out[suf]['bio_pior'] = {k: v for k, v in pior.items() if any(s in k for s in ('tornozelo', 'joelho', 'quadril', 'cotovelo', 'punho'))}
# colisão membro × corpo (malha) em todos os quadros
P = G.pose.bones; W = G.matrix_world
PH = lambda b: W @ P[b].head
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py", encoding="utf-8").read())
for suf in ('_ANTES', '_CHAO1611'):
    a = bpy.data.actions[N + suf]; G.animation_data.action = a; f0, f1 = map(int, a.frame_range)
    pior = {}
    for f in range(f0, f1 + 1):
        sc.frame_set(f); bpy.context.view_layer.update()
        for mb, (pen, nrm, n) in colisoes().items():
            if pen > pior.get(mb, (0, 0))[0]: pior[mb] = (round(pen * 1000, 1), f)
    out[suf]['colisao_mm'] = pior
# diferença de pose ANTES × CHAO (ossos do corpo, sem dedos): onde mudou
G.animation_data.action = bpy.data.actions[N + '_ANTES']
a = bpy.data.actions[N + '_ANTES']; f0, f1 = map(int, a.frame_range)
CH = ['Hips', 'Spine2', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot', 'LeftLeg', 'RightLeg']
dif = {}
for f in range(f0, f1 + 1):
    G.animation_data.action = bpy.data.actions[N + '_ANTES']; sc.frame_set(f); bpy.context.view_layer.update()
    A = {b: (W @ P[b].head).copy() for b in CH}
    G.animation_data.action = bpy.data.actions[N + '_CHAO1611']; sc.frame_set(f); bpy.context.view_layer.update()
    for b in CH:
        d = ((W @ P[b].head) - A[b]).length
        if d > dif.get(b, (0, 0))[0]: dif[b] = (round(d * 1000, 1), f)
out['mudanca_mm'] = dif
json.dump(out, open(D + 'verif_' + N + '.json', 'w'), indent=0, default=str)
res = {}
for suf in ('_ANTES', '_CHAO1611'):
    r = out[suf]
    res[suf] = {k: r[k] for k in ('dentro_mm', 'dentro_onde', 'tenis_min_mm', 'corpo_min_mm', 'maos_min_mm', 'deslize_max_mm_Left', 'deslize_max_mm_Right',
                                  'deslize_Left', 'deslize_Right', 'apoio_Left', 'apoio_Right', 'bio_resumo', 'colisao_mm')}
res['mudanca_mm'] = dif
result = res
