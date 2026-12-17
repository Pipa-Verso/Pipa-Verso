import bpy, mathutils, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
ref = bpy.data.collections["Ref_Assets_T3"]
nomes = ['n9','n8','n7','n6','n5','n4','n3','n2','n1','n0','Mirror_main','Helpders','Door_right','Door_left','Cube.002','Cabin','arrow_up','arrow_down']
for n in sorted(nomes):
    o = bpy.data.objects.get(n)
    if o is None or o.type != 'MESH': print(n, o.type if o else None); continue
    bb = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
    print(n, [round(mx[i] - mn[i], 3) for i in range(3)], "centro", [round((mn[i] + mx[i]) / 2 - (460, 500, 0)[i], 3) for i in range(3)], [m.name if m else None for m in o.data.materials], "pai", o.parent.name if o.parent else "-", "faces", len(o.data.polygons))
foto_lib.foto("a1_sofa", (440, 500, 0.5), 7, 200, 25)
foto_lib.foto("a2_balcao", (450, 500, 0.5), 4, 200, 25)
foto_lib.foto("a3_elevador", (460, 500, 1.2), 6, 200, 15)
