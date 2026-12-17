import bpy
from mathutils import Vector
p = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo\Vila do Relo.blend"
with bpy.data.libraries.load(p, link=True) as (src, dst):
    dst.collections = [c for c in src.collections if c in ("Asfalto", "Calcada", "Rua", "Morro", "Grama", "Terra", "Mapa_ChaoIrregular", "Patamares_pedra")]
for c in dst.collections:
    if not c: continue
    obs = list(c.all_objects); print("==", c.name, len(obs))
    for o in obs[:40]:
        if o.type != 'MESH': continue
        cs = [o.matrix_world @ Vector(b) for b in o.bound_box]
        print("   ", o.name[:40], "x", round(min(v.x for v in cs)), round(max(v.x for v in cs)), "y", round(min(v.y for v in cs)), round(max(v.y for v in cs)), "z", round(min(v.z for v in cs), 2), round(max(v.z for v in cs), 2))
for l in list(bpy.data.libraries): bpy.data.batch_remove(ids=[l])
