import bpy, json
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette")
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
G.hide_set(True); bpy.data.objects["Default"].hide_set(True); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
for x in (0.24, 0.26, 0.50, 0.56, 0.60):
    for y in (-0.62, -0.66, -0.70, -0.74, -0.79):
        ok, loc, n, i, ob, mw = sc.ray_cast(dg, O + Vector((x, y, 0.6)), Vector((0, 0, -1)))
        print(f"x={x:.2f} y={y:+.2f}", ob.name[:12] if ok else None, round((loc - O).z, 3) if ok else None, "n.z %.2f" % n.z if ok else "")
G.hide_set(False); bpy.data.objects["Default"].hide_set(False)
