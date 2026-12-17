import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; C = bpy.data.objects["Default"]; G = bpy.data.objects["Genies"]
nomes = {g.index: g.name for g in C.vertex_groups}
mao = [v.index for v in C.data.vertices if v.groups and "Hand" in nomes[max(v.groups, key=lambda x: x.weight).group]]
for acao, pipa, fr in (("planar_APROVADA", "pipa_planar", 15), ("pegar_pipa", "pipa_pegar", 28)):
    G.animation_data.action = bpy.data.actions[acao]; K = bpy.data.objects[pipa]
    hid = K.hide_get(); K.hide_set(False)
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    mk = K.evaluated_get(dg).to_mesh()
    seda = BVHTree.FromPolygons([v.co.copy() for v in mk.vertices], [tuple(p.vertices) for p in mk.polygons if p.material_index == 0])
    nseda = sum(1 for p in mk.polygons if p.material_index == 0); K.evaluated_get(dg).to_mesh_clear()
    mc = C.evaluated_get(dg).to_mesh(); inv = K.matrix_world.inverted() @ C.matrix_world
    pior = (-9, None)
    for i in mao:
        q = inv @ mc.vertices[i].co
        h = seda.ray_cast(Vector((q.x, q.y, 1.0)), Vector((0, 0, -1)))
        if h[0] is not None and q.z - h[0].z > pior[0]: pior = (q.z - h[0].z, (round(q.x, 3), round(q.y, 3), round(q.z, 3), round(h[0].z, 3)))
    C.evaluated_get(dg).to_mesh_clear(); K.hide_set(hid)
    print(acao, "faces seda", nseda, "pior", round(pior[0] * 1000, 1), "mm", pior[1])
G.animation_data.action = bpy.data.actions["pegar_pipa"]
