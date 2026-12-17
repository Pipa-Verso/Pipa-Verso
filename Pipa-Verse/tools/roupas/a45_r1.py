import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, foto, ali_45 as A
for m in (camisa, camiseta, foto, A): importlib.reload(m)
pre = A.regata_pre()
be = A.regata_ext(pre); print(A.VIRADAS[:20]); A.bainhas(be, A.REG_EXT)
bi = A.regata_int(pre); A.bainhas(bi, A.REG_INT)
camisa.objeto('A4_teste_int', bi, 'A4_Regata', (0.03, 0.03, 0.03, 1))
camisa.objeto('A4_teste_ext', be, 'A4_Regata', (0.25, 0.25, 0.28, 1))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for v in ('frente', '34', 'costas'):
    foto.ver('a45_r1_' + v, ['Corpo_F', 'A4_Regata'], v, perto=((0, 0.02, 1.05), 0.75))
foto.ver('a45_r1_z1', ['Corpo_F', 'A4_Regata'], '34', perto=((0.11, -0.02, 1.10), 0.22))
foto.ver('a45_r1_z2', ['Corpo_F', 'A4_Regata'], 'lado', perto=((0.12, 0.02, 1.06), 0.25))
