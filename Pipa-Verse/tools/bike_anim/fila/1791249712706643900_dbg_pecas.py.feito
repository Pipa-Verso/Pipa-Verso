import bpy
sc = bpy.context.scene; sc.frame_set(0)
O = bpy.data.objects["Genies"].matrix_world.translation
for n in ("Bike_raiz", "Crankset", "Pendal_Left", "Pendal_R", "Saddle", "Body"):
    o = bpy.data.objects[n]
    print(n, "pai", o.parent.name if o.parent else None, "mundo-O", tuple(round(a - b, 3) for a, b in zip(o.matrix_world.translation, O)), "loc", tuple(round(v, 3) for v in o.location), "anim", o.animation_data.action.name if o.animation_data and o.animation_data.action else None)
