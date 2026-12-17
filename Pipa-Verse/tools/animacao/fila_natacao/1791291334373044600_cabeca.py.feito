import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
O = G.matrix_world.translation
dg = bpy.context.evaluated_depsgraph_get()
for nome in ("unified-face", "Default"):
    ob = bpy.data.objects[nome]; me = ob.evaluated_get(dg).to_mesh(); vs = [ob.matrix_world @ v.co - O for v in me.vertices]; ob.evaluated_get(dg).to_mesh_clear()
    sel = [v for v in vs if v.z > 1.0] if nome == "Default" else vs
    print(nome, len(vs), "x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (min(v.x for v in sel), max(v.x for v in sel), min(v.y for v in sel), max(v.y for v in sel), min(v.z for v in sel), max(v.z for v in sel)))
    # largura da cabeça por faixa de altura
    if nome == "unified-face":
        for z0 in [1.0 + 0.05 * i for i in range(12)]:
            f = [v for v in vs if z0 <= v.z < z0 + 0.05]
            if f: print("  z %.2f: x %.3f..%.3f  y %.3f..%.3f (%d)" % (z0, min(v.x for v in f), max(v.x for v in f), min(v.y for v in f), max(v.y for v in f), len(f)))
print([o.name for o in G.children])
