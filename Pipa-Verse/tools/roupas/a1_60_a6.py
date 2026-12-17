import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1, ali_6
for m in (camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1, ali_6): importlib.reload(m)
bm = ali_6.jaqueta(); j = camisa.objeto('A6_Jaqueta', bm, 'A6_Jaqueta', (0.9, 0.3, 0.6, 1)); bm.free()
bm = ali_6.top(); t = camisa.objeto('A6_Top', bm, 'A6_Top', (0.95, 0.95, 0.95, 1)); bm.free()
# calça = mesma jogger do conjunto 1 (cópia da malha)
src = bpy.data.objects['A1_Calca']; c = bpy.data.objects.get('A6_Calca')
if c: bpy.data.objects.remove(c, do_unlink=True)
c = src.copy(); c.data = src.data.copy(); c.name = c.data.name = 'A6_Calca'
col = bpy.data.collections.get('A6_Calca') or bpy.data.collections.new('A6_Calca')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
col.objects.link(c)
ali_6.atributos_jaqueta(j); ali_6.atributos_calca(c)
V = ali_6.VAR6['rosa']
ali_1.previa(j, ali_6.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta(ali_6.JAQ6))
ali_1.previa(c, ali_6.regioes_calca(V), ali_1._lin(V['corpo']), ali_1.franzidos_calca())
ali_1.previa(t, ali_6.regioes_top(), ali_1._lin('#F2F2EF'))
print('faces jaqueta', len(j.data.polygons), 'top', len(t.data.polygons))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
C = ['Corpo_F', 'A6_Jaqueta', 'A6_Calca']
for v in ('frente', '34', 'costas', 'lado'):
    foto.ver('a6_p_' + v, C, v, perto=((0, 0, 0.70), 2.7))
foto.ver('a6_p_top', ['Corpo_F', 'A6_Top'], 'frente', perto=((0, 0, 1.0), 0.6))
foto.ver('a6_p_top34', ['Corpo_F', 'A6_Top'], '34', perto=((0, 0, 1.0), 0.6))
foto.ver('a6_p_topc', ['Corpo_F', 'A6_Top'], 'costas', perto=((0, 0, 1.0), 0.6))
bpy.ops.wm.save_mainfile()
