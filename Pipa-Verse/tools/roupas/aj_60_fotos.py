import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
PECAS = {'A9_Calca': ['A9_Calca_azul', 'A9_Calca_cinza'], 'A14_Short': ['A14_Short_azul', 'A14_Short_preto'],
         'A15_Short': ['A15_Short_lacos', 'A15_Short_flores']}
ZOOM = {'A9_Calca': [('barra', '34', (0.05, -0.02, 0.15), 0.28), ('cos', 'frente', (0.0, -0.02, 0.78), 0.30)],
        'A14_Short': [('barra', '34', (0.08, -0.03, 0.62), 0.20), ('cos', 'frente', (0.0, -0.02, 0.79), 0.26)],
        'A15_Short': [('cos', 'frente', (0.0, -0.03, 0.81), 0.22), ('aplique', '34', (-0.08, -0.06, 0.69), 0.16)]}
for col, nomes in PECAS.items():
    for nome in nomes:
        for n in nomes: bpy.data.objects[n].hide_viewport = (n != nome)
        perto = ((0.0, 0.0, 0.46), 1.05) if col == 'A9_Calca' else ((0.0, 0.0, 0.71), 0.55)
        for v in ('frente', '34', 'lado', 'costas'):
            foto.ver(f'aj_F_{nome}_{v}', ['Corpo_F', col], v, perto=perto)
        for (z, v, c, d) in ZOOM[col]:
            foto.ver(f'aj_F_{nome}_z{z}', ['Corpo_F', col], v, perto=(c, d))
    for n in nomes: bpy.data.objects[n].hide_viewport = False
