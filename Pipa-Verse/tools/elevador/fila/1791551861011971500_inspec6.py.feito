import bpy, mathutils
cab = bpy.data.objects["Cabin"]; me = cab.data; M = cab.matrix_world
vs = [M @ v.co for v in me.vertices]
mn = [min(v[i] for v in vs) for i in range(3)]; mx = [max(v[i] for v in vs) for i in range(3)]
print("cabin", [round(v, 3) for v in mn], [round(v, 3) for v in mx])
cx, cy = (mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2
fr = [p for p in me.polygons if (M.to_3x3() @ p.normal).normalized().y > 0.9 and (M @ p.center).y > mx[1] - 0.15]
xs = sorted(set(round((M @ me.vertices[i].co).x - cx, 3) for p in fr for i in p.vertices)); zs = sorted(set(round((M @ me.vertices[i].co).z - mn[2], 3) for p in fr for i in p.vertices))
print("frente x rel", xs, "z", zs, "faces", len(fr))
for n in ("Door_left", "Door_right", "Cube.002", "Mirror_main", "Helpders"):
    o = bpy.data.objects[n]; b = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    print(n, "x", round(min(v.x for v in b) - cx, 3), round(max(v.x for v in b) - cx, 3), "y", round(min(v.y for v in b) - cy, 3), round(max(v.y for v in b) - cy, 3), "z", round(min(v.z for v in b) - mn[2], 3), round(max(v.z for v in b) - mn[2], 3))
