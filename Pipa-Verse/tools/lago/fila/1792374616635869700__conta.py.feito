import bpy
from collections import Counter
c = Counter()
for o in bpy.data.collections["Fundo_lago"].all_objects:
    k = o.name.split("_")[0]; c[k] += sum(len(f.vertices) - 2 for f in o.data.polygons)
print(dict(c))
