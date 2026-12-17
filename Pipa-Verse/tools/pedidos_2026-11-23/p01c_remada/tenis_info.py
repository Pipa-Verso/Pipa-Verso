import bpy
p = "D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Tenis_QuebradaStore.blend"
with bpy.data.libraries.load(p, link=False) as (src, dst):
    print("objetos:", [n for n in src.objects])
    print("armaduras:", list(src.armatures), "coleções:", list(src.collections))
G = bpy.data.objects['Genies']
print("Genies escala", tuple(G.scale), "ossos pé repouso:")
for b in ('LeftFoot', 'LeftFootBind', 'LeftToeBase', 'LeftToeBaseBind', 'RightFoot', 'LeftLeg', 'Hips'):
    bb = G.data.bones[b]; print(" ", b, [round(c, 4) for c in bb.head_local], [round(c, 4) for c in bb.tail_local], bb.parent.name if bb.parent else None)
print(bpy.data.filepath, G.animation_data.action.name)
