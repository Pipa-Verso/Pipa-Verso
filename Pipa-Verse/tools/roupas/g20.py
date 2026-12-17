import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri(); sc = bpy.context.scene
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
tmp = bpy.data.collections.get('Ver_conj') or bpy.data.collections.new('Ver_conj')
if tmp.name not in sc.collection.children: sc.collection.children.link(tmp)
for n in ('C1', 'C2', 'C3', 'C4', 'C5'):
    for o in list(tmp.objects): tmp.objects.unlink(o)
    for t in ('Blusa_', 'Short_'):
        o = bpy.data.objects[t + n]; tmp.objects.link(o); o.hide_viewport = o.hide_render = False
    for vista in ('frente', '34', 'costas'):
        foto.ver(f'g20_{n}_{vista}', ['Corpo_F', 'Ver_conj'], vista, perto=((0, 0, 0.92), 1.2))
for o in list(tmp.objects): tmp.objects.unlink(o)
