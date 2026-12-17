import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP, foto, poses as P; importlib.reload(AP); importlib.reload(foto)
foto.hdri()
ESTADO = {lc.name: lc.hide_viewport for lc in bpy.context.view_layer.layer_collection.children}
L = [('A2_Vestido_roxo', 'bracos_cima', 'cima'), ('A2_Vestido_roxo', 'passo', 'baixo'), ('A2_Vestido_roxo', 'agachar', 'baixo'),
     ('A2_Short_roxo', 'passo', 'baixo'), ('A2_Short_roxo', 'agachar', 'baixo'), ('A2_Munhequeira_roxo', 'bracos_frente', 'cima'),
     ('A2_Meiao', 'agachar', 'baixo'), ('A3_Top_rosa', 'bracos_cima', 'cima'), ('A3_Top_rosa', 'torcer', 'cima'),
     ('A3_Saia_rosa', 'passo', 'baixo'), ('A3_Saia_rosa', 'agachar', 'baixo'), ('A3_Short_forro_rosa', 'passo', 'baixo'),
     ('A3_Luva_rosa', 'bracos_frente', 'cima'), ('A3_Polaina_rosa', 'agachar', 'baixo'),
     ('A8_Legging_flare_rosa', 'passo', 'baixo'), ('A8_Legging_flare_rosa', 'agachar', 'baixo'),
     ('A10_Saia_plissada_preto', 'passo', 'baixo'), ('A10_Saia_plissada_preto', 'agachar', 'baixo'),
     ('A12_Ciclista_preto', 'passo', 'baixo'), ('A12_Ciclista_preto', 'agachar', 'baixo'),
     ('A13_Legging_preto', 'passo', 'baixo'), ('A13_Legging_preto', 'agachar', 'baixo'),
     ('A13_Saia_preto', 'passo', 'baixo'), ('A13_Saia_preto', 'agachar', 'baixo')]
for n, ps, t in L:
    AP.fotos_pose(n, (ps,), tipo=t)
esq = bpy.data.objects['Esq_M']
for n, ps in (('A2_Vestido_roxo_M', 'passo'), ('A13_Legging_preto_M', 'agachar')):
    o = bpy.data.objects[n]; col = o.users_collection[0]
    for x in col.objects: x.hide_viewport = (x != o)
    P.aplicar(esq, ps); foto.ver(f'aj_P_{n}_{ps}_34', ['Corpo_M', col.name], '34'); P.zerar(esq)
    for x in col.objects: x.hide_viewport = False
for lc in bpy.context.view_layer.layer_collection.children:
    if lc.name in ESTADO: lc.hide_viewport = ESTADO[lc.name]
print('visibilidade das coleções devolvida')
