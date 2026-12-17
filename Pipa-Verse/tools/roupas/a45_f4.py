import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
N = sys.argv[-1] if False else 'a45_f4'
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver(f'{N}_{v}', ['Corpo_F', 'A4_Regata'], v, perto=((0, 0.02, 1.04), 0.70))
foto.ver(f'{N}_z1', ['Corpo_F', 'A4_Regata'], 'frente', perto=((0, -0.05, 1.05), 0.30))
foto.ver(f'{N}_z2', ['Corpo_F', 'A4_Regata'], '34', perto=((0.10, -0.03, 1.12), 0.20))
