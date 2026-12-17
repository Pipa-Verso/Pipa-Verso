import bpy
bpy.context.scene.frame_set(1)
for n in ("Veiculo_Fusca", "Fusca_Pivo_DE", "Fusca_Pivo_DD", "Fusca_Roda_TE", "Fusca_Roda_TD", "Fusca_Roda_DE"):
    o = bpy.data.objects[n]; print(n, "loc", tuple(round(v, 3) for v in o.location), "mundo", tuple(round(v, 3) for v in o.matrix_world.translation), "pai", o.parent.name if o.parent else None)
for o in bpy.data.collections["Fusca"].objects:
    if o.type == 'MESH' and "_Roda_" not in o.name:
        ys = [v.co.y for v in o.data.vertices]; xs = [v.co.x for v in o.data.vertices]
        if ys and (max(ys) > 2.2 or min(ys) < -2.2 or max(xs) > 1 or min(xs) < -1): print("fora:", o.name, min(xs), max(xs), min(ys), max(ys))
