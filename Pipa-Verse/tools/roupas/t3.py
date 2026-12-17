import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx; importlib.reload(tx)
from collections import Counter
for n in ['Bone_policial']:
    o = bpy.data.objects[n]; a = o.data.attributes.get('peca')
    print(n, Counter(int(d.value) for d in a.data) if a else None)
for n, c in [('Camisa_gari', tx.GARI_CAMISA), ('Calca_gari', tx.GARI_CALCA), ('Camisa_policial', tx.POL_CAMISA), ('Calca_policial', tx.POL_CALCA), ('Bone_policial', tx.POL_BONE)]:
    t0 = time.time(); tx.fazer(n, c); print(n, 's', round(time.time() - t0, 1))
