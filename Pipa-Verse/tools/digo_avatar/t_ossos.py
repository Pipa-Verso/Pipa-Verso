import bpy
for nm in ['Digo_novo_rig','Genies_bind']:
    a = bpy.data.objects[nm]; M = a.matrix_world
    print('==', nm, len(a.data.bones))
    for b in a.data.bones:
        h = M @ b.head_local; t = M @ b.tail_local
        print(b.name, b.parent.name if b.parent else '-', tuple(round(x,3) for x in h), tuple(round(x,3) for x in t))
m = bpy.data.objects['Digo_novo_malha']
print('malha mods', [(md.type, md.name, getattr(md,'object',None)) for md in m.modifiers], m.parent, m.matrix_world.translation)
print('mats', [s.material.name if s.material else None for s in m.material_slots])
