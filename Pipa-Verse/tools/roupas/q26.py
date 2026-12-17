import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, detalhes, foto
for m in (camisa, calca, detalhes, jeans, foto): importlib.reload(m)
sc = bpy.context.scene
tmp = bpy.data.collections.get('Calcas_teste') or bpy.data.collections.new('Calcas_teste')
if tmp.name not in sc.collection.children: sc.collection.children.link(tmp)
for o in list(tmp.objects): bpy.data.objects.remove(o)
o = camisa.objeto('T_jeans', jeans.montar(), 'Calcas_teste', (0.08, 0.08, 0.09, 1))
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
G = ['Corpo_F', 'Calcas_teste']
foto.ver('q26_34', G, '34', perto=((0.04, -0.02, 0.62), 0.55))
foto.ver('q26_lado', G, 'lado', perto=((0.0, 0.0, 0.66), 0.40))
foto.ver('q26_frente', G, 'frente', perto=((0.0, -0.02, 0.66), 0.40))
