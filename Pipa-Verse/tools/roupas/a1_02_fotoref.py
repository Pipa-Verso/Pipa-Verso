import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
c = bpy.data.collections.get('A1_Ref_track')
if c:
    for o in list(c.objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(c)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for v in ('frente', 'lado', '34'):
    foto.ver('a1_ref_' + v, ['Corpo_F', 'A1_Ref_windbreaker', 'A1_Ref_joggers'], v, perto=((0, 0, 0.75), 1.9))
