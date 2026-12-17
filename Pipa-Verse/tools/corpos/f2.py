import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/corpos")
import formas, foto; importlib.reload(formas); importlib.reload(foto)
formas.aplicar()
import json; print(json.dumps(formas.medir(), indent=0))
T = ['Menino_antes', 'Menino_novo', 'Menina_nova', 'Menina_antes']
for v in ['frente', '34']:
    foto.ver('f2_' + v, T + ['Esqueleto_Esq_' + t for t in T], v, lente=50, folga=1.0)
for t in ['Menino_novo', 'Menina_nova']:
    foto.ver('f2_lado_' + t, [t, 'Esqueleto_Esq_' + t], 'lado', lente=50, folga=1.1)
    foto.ver('f2_rosto_' + t, [t, 'Esqueleto_Esq_' + t], 'frente', perto=((0, 0, 1.33), 0.55))
    foto.ver('f2_rosto34_' + t, [t, 'Esqueleto_Esq_' + t], '34', perto=((0, 0, 1.33), 0.55))
