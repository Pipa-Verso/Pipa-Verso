import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, foto, ali_1
for m in (camisa, moletom, camiseta, calca, jeans, foto, ali_1): importlib.reload(m)
bm = ali_1.jaqueta()
o = camisa.objeto('A1_Jaqueta', bm, 'A1_Jaqueta', (0.85, 0.25, 0.45, 1)); bm.free()
print('faces', len(o.data.polygons), 'verts', len(o.data.vertices))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver('a1_j3_' + v, ['Corpo_F', 'A1_Jaqueta'], v, perto=((0, 0, 0.98), 1.45))
