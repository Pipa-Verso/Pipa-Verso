import bpy
sc=bpy.context.scene; sc.render.fps=30
g=bpy.data.objects['Genies']
K=['Hips','LeftFoot','RightFoot','LeftToeBase','RightToeBase','LeftHand','RightHand','Head','LeftLeg','RightLeg']
pares={'cadeira_sentar':'cadeira_sentar','cadeira_sentado':'cadeira_sentado','cadeira_levantar':'cadeira_levantar','pegar_chao':'pegar_chao_genies','reacao_cambalear':'reacao_cambalear_APROVADA','reacao_cair':'reacao_cair_APROVADA','reacao_levantar':'reacao_levantar_APROVADA'}
r={'nb_genies':len(g.data.bones)}
for n,src in pares.items():
    fa=bpy.data.objects['FBX_'+n]
    g.animation_data_create(); g.animation_data.action=bpy.data.actions[src]
    a0,a1=map(int,bpy.data.actions[src].frame_range)
    pior=0; qual=None
    for f in range(a0,a1+1):
        sc.frame_set(f+1); Mf={b:(fa.matrix_world@fa.pose.bones[b].head) for b in K}
        sc.frame_set(f); 
        for b in K:
            d=((g.matrix_world@g.pose.bones[b].head)-Mf[b]).length
            if d>pior: pior=d; qual=(b,f)
    # comparar também com deslocamento 0 (se o FBX começa no mesmo número)
    r[n]=dict(src=src, frames=(a0,a1), dif_mm=round(pior*1000,2), onde=qual)
g.animation_data.action=None
result=r
