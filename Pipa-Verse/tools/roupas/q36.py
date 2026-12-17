import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, detalhes, tenis, foto
for m in (camisa, detalhes, tenis, foto): importlib.reload(m)
col = bpy.data.collections.get('Tenis') or bpy.data.collections.new('Tenis')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
o = bpy.data.objects.get('Tenis_base')
if o: bpy.data.objects.remove(o)
o = camisa.objeto('Tenis_base', tenis.montar(), 'Tenis', (0.92, 0.92, 0.92, 1))
print('TEN', len(o.data.vertices), 'vert', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
G = ['Corpo_F', 'Tenis']
foto.ver('q36_34', G, '34', perto=((0.07, -0.04, 0.05), 0.30))
foto.ver('q36_lado', G, 'lado', perto=((0.07, -0.04, 0.05), 0.30))
foto.ver('q36_frente', G, 'frente', perto=((0.0, -0.04, 0.06), 0.40))
foto.ver('q36_tras', G, '34c', perto=((0.07, 0.0, 0.06), 0.30))
bpy.ops.wm.save_mainfile()
