import bpy, mathutils
D = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/"
with bpy.data.libraries.load(D + "Elevator_t3.blend", link=False) as (src, dst):
    dst.objects = ["Cabin", "Door_left", "Door_right", "Cube.002"]
for o in dst.objects:
    print(o.name, "loc", tuple(round(v, 3) for v in o.location), "rot", tuple(round(v, 3) for v in o.rotation_euler), "esc", tuple(round(v, 3) for v in o.scale), "pai", o.parent)
cab = dst.objects[0]; me = cab.data; M = cab.matrix_world
vs = [M @ v.co for v in me.vertices]
print("cabin min", [round(min(v[i] for v in vs), 3) for i in range(3)], "max", [round(max(v[i] for v in vs), 3) for i in range(3)])
# faces viradas para +Y perto da frente: largura do vão
fr = [p for p in me.polygons if (M.to_3x3() @ p.normal).y > 0.9 and (M @ p.center).y > max(v.y for v in vs) - 0.12]
xs = sorted(set(round((M @ me.vertices[i].co).x, 3) for p in fr for i in p.vertices)); zs = sorted(set(round((M @ me.vertices[i].co).z, 3) for p in fr for i in p.vertices))
print("frente: x", xs, "z", zs)
print("slots cabine", [s.material.name if s.material else None for s in cab.material_slots], "faces por slot", [sum(1 for p in me.polygons if p.material_index == k) for k in range(len(cab.material_slots))])
for o in dst.objects: bpy.data.objects.remove(o, do_unlink=True)
