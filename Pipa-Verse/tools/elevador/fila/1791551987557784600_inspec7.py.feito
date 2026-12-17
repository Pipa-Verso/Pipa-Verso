import bpy
o = bpy.data.objects["T3_Elevador_Terreo_Cabin"]; me = o.data; M = o.matrix_world
g = bpy.data.objects["T3_Elevador_Terreo"].matrix_world.inverted()
ps = [p for p in me.polygons if p.material_index == 1]
zs = [(g @ (M @ p.center)).z for p in ps]; ns = [(M.to_3x3() @ p.normal).normalized().z for p in ps]
print("faces slot 1:", len(ps), "z", round(min(zs), 3), round(max(zs), 3), "normal z", round(min(ns), 2), round(max(ns), 2))
