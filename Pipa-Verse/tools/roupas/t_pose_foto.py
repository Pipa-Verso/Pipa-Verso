import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto; importlib.reload(P); importlib.reload(foto)
foto.hdri()
A = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
pedidos = [('F', 'Esq_F', ['Corpo_F', 'Gari'], 0.0), ('M', 'Esq_M', ['Corpo_M', 'Policial'], 1.2)]
for s, en, cols, x0 in pedidos:
    esq = bpy.data.objects[en]
    P.aplicar(esq, 'agachar')
    foto.ver(f'pz_{s}_agachar_frente', cols, 'frente', perto=((x0, -0.15, 0.80), 0.6))
    foto.ver(f'pz_{s}_agachar_lado', cols, 'lado', perto=((x0, -0.15, 0.80), 0.6))
    P.aplicar(esq, 'bracos_cima')
    foto.ver(f'pz_{s}_bracos_cima', cols, 'costas', perto=((x0, 0.0, 1.15), 0.55))
    P.aplicar(esq, 'passo')
    foto.ver(f'pz_{s}_passo', cols, '34', perto=((x0, -0.05, 0.55), 0.9))
    P.zerar(esq)
