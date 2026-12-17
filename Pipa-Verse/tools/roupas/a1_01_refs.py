import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
L = [('WardrobeGear/rec5Q0ZtOVUa7gI3x', 'A1_Ref_windbreaker'), ('WardrobeGear/reciCL9gnBg7fACgu', 'A1_Ref_track'),
     ('WardrobeGear/32120a4df3eee4eb', 'A1_Ref_sweater'), ('WardrobeGear/recTFNZjO1P9kq278', 'A1_Ref_joggers')]
for pid, nome in L:
    if bpy.data.collections.get(nome): continue
    objs = ip.importar(pid, nome, False)
    print(nome, [(o.name, len(o.data.vertices)) for o in objs])
for o in bpy.data.objects:
    if o.name.startswith('A1_Ref'):
        z = [o.matrix_world @ v.co for v in o.data.vertices]
        print(o.name, 'x', round(min(p.x for p in z),3), round(max(p.x for p in z),3), 'z', round(min(p.z for p in z),3), round(max(p.z for p in z),3), 'y', round(min(p.y for p in z),3), round(max(p.y for p in z),3))
