import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, camisa, ali_23 as A; [importlib.reload(m) for m in (foto, camisa, A)]
t0 = time.time()
bm, campo = A.montar_vestido()
o = camisa.objeto('A2_Vestido_roxo', bm, 'A2_Vestido', (0.30, 0.08, 0.55, 1)); bm.free()
print('tempo', round(time.time() - t0, 1), 'tri', sum(len(p.vertices) - 2 for p in o.data.polygons))



