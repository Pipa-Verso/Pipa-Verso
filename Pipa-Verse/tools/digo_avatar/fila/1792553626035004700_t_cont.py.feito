import bpy
tot = 0
for o in bpy.data.collections['Digo_avatar'].objects:
    n = len(o.data.vertices); t = sum(len(p.vertices)-2 for p in o.data.polygons); tot += t
    sk = len(o.data.shape_keys.key_blocks)-1 if o.data.shape_keys else 0
    print(f'{o.name:14s} vértices {n:6d} triângulos {t:6d} formas {sk:3d} material {o.data.materials[0].name if o.data.materials else "-"}')
print('triângulos total', tot)
