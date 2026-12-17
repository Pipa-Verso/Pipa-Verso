# mão x seda: cada vértice da mão debaixo da seda tem de ficar ABAIXO da superfície (raio vertical no espaço da pipa)
import bpy, re
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; C = bpy.data.objects["Default"]; K = bpy.data.objects["pipa_planar"]
me = K.data
seda = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons if p.material_index == 0])
nomes = {g.index: g.name for g in C.vertex_groups}
ids = [v.index for v in C.data.vertices if v.groups and "Hand" in nomes[max(v.groups, key=lambda x: x.weight).group]]
for fr in (0, 8, 15, 23, 30, 45):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); mc = C.evaluated_get(dg).to_mesh()
    inv = K.matrix_world.inverted() @ C.matrix_world
    fura = 0; pior = -9.0; perto = 9.0
    for i in ids:
        p = inv @ mc.vertices[i].co
        hit = seda.ray_cast(Vector((p.x, p.y, 1.0)), Vector((0, 0, -1)))
        if hit[0] is None: continue
        dz = p.z - hit[0].z
        pior = max(pior, dz)
        if dz > 0: fura += 1
    C.evaluated_get(dg).to_mesh_clear()
    print(fr, f"vértices da mão acima da seda: {fura}, mais alto {pior*1000:.1f} mm (negativo = abaixo, encostando se perto de 0)")
