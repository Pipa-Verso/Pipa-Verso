import bpy, bmesh, numpy as np
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
ov = bpy.data.objects["Volante_PecasInternas111_0"]; Mv = ov.matrix_world
print("volante matrix_world translation", tuple(round(x, 3) for x in Mv.translation - O), "pai", ov.parent.name if ov.parent else None)
bm = bmesh.new(); bm.from_mesh(ov.data); bm.verts.ensure_lookup_table(); vis = set()
for v in bm.verts:
    if v.index in vis: continue
    pilha = [v]; vis.add(v.index); ps = []
    while pilha:
        a = pilha.pop(); ps.append(tuple(Mv @ a.co - O))
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vis: vis.add(b.index); pilha.append(b)
    P = np.array(ps); mn = P.min(axis=0); mx = P.max(axis=0)
    if len(ps) > 20: print(len(ps), "centro", np.round((mn + mx) / 2, 3), "tam", np.round(mx - mn, 3))
# avaliado (com modificadores/pais) x dados crus
dg = bpy.context.evaluated_depsgraph_get(); me = ov.evaluated_get(dg).to_mesh()
P = np.array([tuple(Mv @ v.co - O) for v in me.vertices]); print("avaliado: caixa", np.round(P.min(axis=0), 3), np.round(P.max(axis=0), 3)); ov.evaluated_get(dg).to_mesh_clear()
print("mãos agora:", [tuple(round(x, 3) for x in (G.matrix_world @ G.pose.bones[b].head) - O) for b in ("LeftHand", "RightHand")])
