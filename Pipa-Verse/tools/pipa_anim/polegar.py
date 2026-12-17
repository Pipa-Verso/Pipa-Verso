import bpy, math
from mathutils.bvhtree import BVHTree
G = bpy.data.objects["Genies"]; car = bpy.data.objects["carretel_manivela"]; CORPO = bpy.data.objects["Default"]
sc = bpy.context.scene; sc.frame_set(0)
dg = bpy.context.evaluated_depsgraph_get()
mo = car.evaluated_get(dg).to_mesh()
bvh = BVHTree.FromPolygons([car.matrix_world @ v.co for v in mo.vertices], [tuple(p.vertices) for p in mo.polygons])
nomes = {gr.index: gr.name for gr in CORPO.vertex_groups}
def pior():
    dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); m = (9, None, None)
    for v in me.vertices:
        if not v.groups: continue
        n = nomes[max(v.groups, key=lambda x: x.weight).group]
        if not n.startswith("LeftHand"): continue
        p = CORPO.matrix_world @ v.co; r = bvh.find_nearest(p, 0.05)
        if r[0] is None: continue
        d = r[3] if (p - r[0]).dot(r[1]) >= 0 else -r[3]
        if d < m[0]: m = (d, n, tuple(round(x, 3) for x in (car.matrix_world.inverted() @ r[0])))
    CORPO.evaluated_get(dg).to_mesh_clear(); return m
print("antes", pior())
for k in (1, 2, 3):
    pb = G.pose.bones[f"LeftHandThumb{k}"]; print(k, pb.rotation_mode, [round(math.degrees(a)) for a in pb.rotation_euler])
