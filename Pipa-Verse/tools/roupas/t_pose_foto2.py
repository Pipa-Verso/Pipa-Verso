import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto; importlib.reload(P); importlib.reload(foto)
foto.hdri()
for s, en, cols, x0 in [('F', 'Esq_F', ['Corpo_F', 'Gari'], 0.0), ('M', 'Esq_M', ['Corpo_M', 'Policial'], 1.2)]:
    esq = bpy.data.objects[en]; P.aplicar(esq, 'passo')
    foto.ver(f'pz_{s}_passo', cols, '34', perto=((x0, -0.05, 0.55), 0.9))
    foto.ver(f'pz_{s}_passo_lado', cols, 'lado', perto=((x0, 0.0, 0.55), 0.9))
    foto.ver(f'pz_{s}_passo_frente', cols, 'frente', perto=((x0, 0.0, 0.62), 0.6))
    P.zerar(esq)
