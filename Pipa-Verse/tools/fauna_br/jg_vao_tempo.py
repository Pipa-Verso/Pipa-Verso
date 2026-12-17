import bpy
from mathutils import kdtree
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
PL = [v.index for v in g.data.vertices if ("Finger" in dom(v) or "Wrist" in dom(v)) and "_L_" in dom(v)]
PR = [v.index for v in g.data.vertices if ("Finger" in dom(v) or "Wrist" in dom(v)) and "_R_" in dom(v)]
for ac in ("jg_deitar", "jg_deitado"):
    arm.animation_data.action = bpy.data.actions[ac]; T = int(bpy.data.actions[ac].frame_end); mn = (9, 0); zmin = 1
    for f in range(0, T + 1, 2):
        sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        A = [g.matrix_world @ me.vertices[i].co for i in PL]; B = [g.matrix_world @ me.vertices[i].co for i in PR]
        zmin = min(zmin, min((g.matrix_world @ v.co).z for v in me.vertices)); g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
        kd = kdtree.KDTree(len(B))
        for i, p in enumerate(B): kd.insert(p, i)
        kd.balance(); d = min(kd.find(p)[2] for p in A)
        if d < mn[0]: mn = (d, f)
    print(f"{ac}: menor vão entre as patas da frente {mn[0]*1000:.0f} mm (q{mn[1]}) | mais baixo {zmin*1000:.1f} mm")
