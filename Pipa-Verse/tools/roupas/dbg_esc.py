import bpy, json, collections
for s in 'FM':
    d = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/roupas/unity/dados/Camiseta_J1_%s.json" % s))
    c = collections.Counter(k // 1000000 for k in d['esconde'])
    print(s, dict(c))
    for ob in bpy.data.collections['Corpo_' + s].objects:
        print('  ', ob.name, ob.get('papel'), len(ob.data.polygons), tuple(round(x, 3) for x in ob.matrix_world.translation), ob.parent.name if ob.parent else None)
    print('  esq', bpy.data.objects['Esq_' + s].matrix_world.translation[:])
