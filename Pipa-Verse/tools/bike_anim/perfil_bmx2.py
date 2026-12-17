import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R = bpy.data.objects["BMX_Azul"]; O = R.matrix_world.translation.copy()
vs, fs = [], []
for o in R.children:
    if o.type != 'MESH' or "Wheel" in o.name or o.name.startswith(("Grip", "Bars", "Peg")): continue
    base = len(vs); vs += [o.matrix_world @ v.co for v in o.data.vertices]; fs += [tuple(base + i for i in p.vertices) for p in o.data.polygons]
bvh = BVHTree.FromPolygons(vs, fs)
for y0 in [x / 100 for x in range(-55, 30, 5)]:
    alto = None
    for dx in (-0.02, 0.0, 0.02):
        h = bvh.ray_cast(O + Vector((dx, y0, 1.5)), Vector((0, 0, -1)))
        if h[0] is not None and (alto is None or h[0].z > alto): alto = h[0].z
    print(f"y {y0:+.2f}: topo do quadro {alto - O.z if alto else None}")
