import bpy
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
raiz = bpy.data.objects.get("Bike_raiz")
if raiz is None:
    raiz = bpy.data.objects.new("Bike_raiz", None); bpy.data.collections["Bike"].objects.link(raiz)
raiz.location = O
for n in ("Body", "Crankset", "Front_Wheel", "Handler_Part", "Rear_Wheel", "Saddle"):
    o = bpy.data.objects[n]
    if o.parent != raiz:
        mw = o.matrix_world.copy(); o.parent = raiz; o.matrix_parent_inverse.identity(); o.matrix_world = raiz.matrix_world @ mw
bpy.context.view_layer.update()
print("bike sob o avatar em", tuple(O), "selim", tuple(round(v, 3) for v in bpy.data.objects["Saddle"].matrix_world.translation))
bpy.ops.wm.save_mainfile()
