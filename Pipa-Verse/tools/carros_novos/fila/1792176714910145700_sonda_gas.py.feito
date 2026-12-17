import bpy
from mathutils import Vector
raiz = bpy.data.objects["Veiculo_CaminhaoGas"]
inv = raiz.matrix_world.inverted()
for o in sorted(raiz.children_recursive, key=lambda o: o.name):
    if o.type != "MESH": continue
    vs = [inv @ (o.matrix_world @ v.co) for v in o.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    print(f"{o.name:60s} y[{mn.y:.2f},{mx.y:.2f}] z[{mn.z:.2f},{mx.z:.2f}] x[{mn.x:.2f},{mx.x:.2f}] {len(o.data.polygons)}f", [m.name for m in o.data.materials][:2])
