import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, camisa, calca, jeans, bermuda, shorts, ali_23 as A; [importlib.reload(m) for m in (foto, camisa, calca, jeans, bermuda, shorts, A)]
bm = A.montar_short()
o = camisa.objeto('A2_Short_roxo', bm, 'A2_Short', (0.30, 0.08, 0.55, 1)); bm.free()
print('tri', sum(len(p.vertices) - 2 for p in o.data.polygons))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
for vista in ('frente', '34', 'sola', 'costas'):
    foto.ver('a23_s1_' + vista, ['Corpo_F', 'A2_Short'], vista, perto=((0, 0, 0.66), 0.7))
