import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP, foto, poses as P; importlib.reload(AP); importlib.reload(foto)
foto.hdri()
BASES = {'A1_Jaqueta': ('bracos_cima', 'torcer'), 'A6_Jaqueta': ('bracos_cima', 'bracos_frente'), 'A11_Moletom': ('bracos_cima', 'bracos_frente'),
         'A4_Regata_Preta': ('bracos_cima', 'torcer'), 'A5_Top_Xadrez': ('bracos_cima', 'torcer'), 'A6_Top': ('bracos_cima', 'torcer'),
         'A4_Luvas_Pretas': ('bracos_frente',), 'A5_Lenco': ('torcer',),
         'A1_Calca': ('passo', 'agachar'), 'A6_Calca': ('passo',), 'A4_Calca_Pink': ('passo', 'agachar'), 'A7_Calca_Vermelha': ('passo', 'agachar'),
         'A9_Calca_azul': ('passo', 'agachar'), 'A11_Calca': ('passo', 'agachar'), 'A14_Short_azul': ('passo', 'agachar'),
         'A14_Short_preto': ('passo', 'agachar'), 'A15_Short_lacos': ('passo', 'agachar'), 'A15_Short_flores': ('passo',),
         'A5_Saia_Jeans': ('passo', 'agachar'), 'A5_Polainas': ('passo', 'agachar'), 'A5_Cinto': ('agachar',)}
TIPO = {'A4_Luvas_Pretas': 'cima', 'A5_Lenco': 'cima', 'A5_Polainas': 'baixo', 'A5_Cinto': 'baixo', 'A5_Saia_Jeans': 'baixo'}
SEL = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BASES)
for n in SEL:
    AP.fotos_pose(n, BASES[n], tipo=TIPO.get(n))
# versão masculina: uma calça e uma jaqueta no corpo M
esq = bpy.data.objects['Esq_M']
for n, ps in (('A9_Calca_azul_M', 'passo'), ('A1_Jaqueta_M', 'bracos_cima')):
    o = bpy.data.objects[n]; col = o.users_collection[0]
    for x in col.objects: x.hide_viewport = (x != o)
    P.aplicar(esq, ps)
    foto.ver(f'aj_P_{n}_{ps}_34', ['Corpo_M', col.name], '34', perto=((0.0, 0.0, 0.5 if 'Calca' in n else 1.0), 1.3))
    P.zerar(esq)
    for x in col.objects: x.hide_viewport = False
