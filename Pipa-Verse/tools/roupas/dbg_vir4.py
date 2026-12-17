import bpy, bmesh, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import jeans; importlib.reload(jeans)
for n in ('Bermuda_jeans_base', 'Bermuda_elastico_base'):
    bm = bmesh.new(); bm.from_mesh(bpy.data.objects[n].data); print('VIR4', n, round(jeans.volume_virilha(bm) * 1000, 1), 'mm'); bm.free()
