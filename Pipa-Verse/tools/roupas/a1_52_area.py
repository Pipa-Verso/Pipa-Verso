import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_1; importlib.reload(ali_1)
for o in bpy.data.objects:
    if o.type == 'MESH' and o.name.split('_')[0] in ('A1', 'A6', 'A11') and 'Ref' not in o.name and o.data.uv_layers.get('map1'):
        print(o.name, round(ali_1.area_uv(o), 3))
