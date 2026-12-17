import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/roupas/a7.py", encoding='utf-8').read())
import texturas as tx; importlib.reload(tx)
from collections import Counter
a = bpy.data.objects['Bone_policial'].data.attributes['peca']; print('TAGS', Counter(int(d.value) for d in a.data))
for n, c in [('Camisa_policial', tx.POL_CAMISA), ('Calca_policial', tx.POL_CALCA), ('Bone_policial', tx.POL_BONE)]:
    t0 = time.time(); tx.fazer(n, c); print(n, 's', round(time.time() - t0, 1))
