import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'costas', 'lado', 'lado2', '34', '34c'): foto.ver('w11_' + v, G, v)
foto.ver('w11_tronco_f', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0)); foto.ver('w11_tronco_c', G, 'costas', perto=((0.0, 0.0, 0.88), 1.0))
foto.ver('w11_barra_perto', G, '34', perto=((0.10, -0.12, 0.66), 0.30)); foto.ver('w11_gola', G, 'frente', perto=((0.0, -0.06, 1.15), 0.3))
