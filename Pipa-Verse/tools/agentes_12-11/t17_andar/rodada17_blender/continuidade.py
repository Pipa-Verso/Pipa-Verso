import bpy
sc = bpy.context.scene; G = bpy.data.objects['Genies']; W = G.matrix_world
def pose(acao, f):
    G.animation_data.action = bpy.data.actions[acao]; sc.frame_set(f); bpy.context.view_layer.update()
    return {pb.name: (W @ pb.head).copy() if False else (W @ pb.matrix).translation.copy() for pb in G.pose.bones}
res = {}
for (a, fa), (b, fb) in [(('reacao_cair', 45), ('reacao_levantar', 0)), (('cadeira_sentar', 54), ('cadeira_sentado', 0)),
                         (('cadeira_sentado', 120), ('cadeira_levantar', 0)), (('cadeira_sentado', 0), ('cadeira_sentado', 120))]:
    for suf in ('_ANTES', '_CHAO1611'):
        A = pose(a + suf, fa); B = pose(b + suf, fb)
        d = max((A[k] - B[k]).length for k in A); w = max(A, key=lambda k: (A[k] - B[k]).length)
        res[f'{a}[{fa}] -> {b}[{fb}]{suf}'] = (round(d * 1000, 1), w)
result = res
