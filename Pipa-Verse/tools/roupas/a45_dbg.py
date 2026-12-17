import bpy, sys, importlib, bmesh; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_45 as A; importlib.reload(A)
corpo = camisa.corpo_bvh()
for n in ('A4_teste_int','A4_teste_ext'):
    bm = bmesh.new(); bm.from_mesh(bpy.data.objects[n].data)
    r = A.faces_viradas(bm, corpo)
    import collections
    print(n, len(r), sorted(collections.Counter((round(f.calc_center_median().x,2), round(f.calc_center_median().z,2)) for f in r).items())[:40])
