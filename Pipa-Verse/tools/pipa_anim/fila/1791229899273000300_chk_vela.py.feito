import bpy, re
sc = bpy.context.scene; C = bpy.data.objects["Default"]; K = bpy.data.objects["pipa_planar"]
nomes = {g.index: re.sub(r"Twist\d", "", g.name.replace("Bind", "")) for g in C.vertex_groups}
mao = [v.index for v in C.data.vertices if v.groups and "Hand" in nomes[max(v.groups, key=lambda x: x.weight).group]]
pior = -9
for fr in range(0, 60, 5):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh()
    inv = K.matrix_world.inverted(); M = C.matrix_world
    zs = [(inv @ (M @ me.vertices[i].co)).z for i in mao]
    C.evaluated_get(dg).to_mesh_clear()
    print(fr, "mão acima da vela (mm):", round(max(zs) * 1000, 1), "vértices acima:", sum(z > 0 for z in zs))
