import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto; importlib.reload(P); importlib.reload(foto)
foto.hdri()
for s, en, cols, x0 in [('F', 'Esq_F', ['Corpo_F', 'Gari'], 0.0), ('M', 'Esq_M', ['Corpo_M', 'Policial'], 1.2)]:
    esq = bpy.data.objects[en]; P.aplicar(esq, 'agachar')
    foto.ver(f'pz_{s}_agachar_34', cols, '34', perto=((x0, -0.15, 0.80), 0.7))
    foto.ver(f'pz_{s}_agachar_lado', cols, 'lado', perto=((x0, -0.15, 0.80), 0.7))
    P.zerar(esq)
