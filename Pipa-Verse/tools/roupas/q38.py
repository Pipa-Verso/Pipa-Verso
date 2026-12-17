import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, detalhes, tenis, foto
for m in (camisa, detalhes, tenis, foto): importlib.reload(m)
o = bpy.data.objects.get('Slide_base')
if o: bpy.data.objects.remove(o)
o = camisa.objeto('Slide_base', tenis.montar_slide(), 'Tenis', (0.1, 0.1, 0.1, 1))
print('SLD', len(o.data.vertices), 'vert', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
t = bpy.data.objects['Tenis_base']; t.hide_viewport = t.hide_render = True
G = ['Corpo_F', 'Tenis']
foto.ver('q38_34', G, '34', perto=((0.07, -0.05, 0.03), 0.30))
foto.ver('q38_lado', G, 'lado', perto=((0.07, -0.05, 0.03), 0.30))
foto.ver('q38_frente', G, 'frente', perto=((0.0, -0.05, 0.04), 0.40))
t.hide_viewport = t.hide_render = False
bpy.ops.wm.save_mainfile()
