import bpy
o = bpy.data.objects["T3_Elevador_Terreo_Cabin"]; me = o.data; M = o.matrix_world
g = bpy.data.objects["T3_Elevador_Terreo"].matrix_world.inverted()
baixo = []
for p in me.polygons:
    n = (M.to_3x3() @ p.normal).normalized(); c = g @ (M @ p.center)
    if n.z < -0.9 and c.z > 1.5 and abs(c.x) < 0.6 and abs(c.y) < 0.6: baixo.append(round(c.z, 3))
print("faces para baixo no meio da cabine (teto interno):", sorted(set(baixo)))
