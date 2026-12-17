import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
if not bpy.data.collections.get('A6_Ref_tank'):
    objs = ip.importar('WardrobeGear/9254e73d30b6bda5', 'A6_Ref_tank', False)
for o in bpy.data.collections['A6_Ref_tank'].objects:
    z = [o.matrix_world @ v.co for v in o.data.vertices]
    print(o.name, len(z), 'z', round(min(p.z for p in z),3), round(max(p.z for p in z),3), 'x', round(max(p.x for p in z),3))
foto.ver('a6_ref_tank', ['Corpo_F', 'A6_Ref_tank'], 'frente', perto=((0, 0, 1.0), 0.7))
foto.ver('a6_ref_tank34', ['Corpo_F', 'A6_Ref_tank'], '34', perto=((0, 0, 1.0), 0.7))
