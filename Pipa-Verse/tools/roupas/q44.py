import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
esq = bpy.data.objects['Esq_F']
for o in bpy.data.collections['Ref_slide_F'].objects:
    if not o.modifiers: o.parent = esq; md = o.modifiers.new('Esqueleto', 'ARMATURE'); md.object = esq
    for p in o.data.polygons: p.use_smooth = True
    o.name = 'Ref_slide_F_0_roupa'
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('q44_slide_34', ['Corpo_F', 'Ref_slide_F'], '34', perto=((0.07, -0.05, 0.04), 0.34))
foto.ver('q44_slide_lado', ['Corpo_F', 'Ref_slide_F'], 'lado', perto=((0.07, -0.05, 0.04), 0.34))
