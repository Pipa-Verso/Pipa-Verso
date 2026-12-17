# Vértices da cabeça (z>1.26 na pose de repouso) que NÃO seguem a cabeça rígida no andar → 100% Head, nas duas malhas.
import bpy, numpy as np
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; T = bpy.data.objects["Digo_novo_malha"]
def coords():
    ev = C.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh(); a = np.empty(len(m.vertices) * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
N.animation_data.action = None
for pb in N.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update(); c0 = coords(); Mw = np.array(C.matrix_world); c0w = c0 @ Mw[:3, :3].T + Mw[:3, 3]
H0 = np.array(N.matrix_world @ N.pose.bones["Head"].matrix)
cab = c0w[:, 2] > 1.26
a = bpy.data.actions["andar"]; N.animation_data.action = a
if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
pior = np.zeros(len(c0))
for f in range(1, 33, 2):
    bpy.context.scene.frame_set(f); c = coords() @ Mw[:3, :3].T + Mw[:3, 3]
    H = np.array(N.matrix_world @ N.pose.bones["Head"].matrix); R = H @ np.linalg.inv(H0)
    rig = c0w @ R[:3, :3].T + R[:3, 3]
    pior = np.maximum(pior, np.linalg.norm(c - rig, axis=1) * cab)
fora = pior > 0.01
print("vértices da cabeça que saem do lugar >1 cm:", int(fora.sum()), "pior", round(float(pior.max()), 3))
idx = np.nonzero(fora)[0].tolist()
for M in (C, T):
    for g in M.vertex_groups:
        if g.name != "Head": g.remove(idx)
    M.vertex_groups["Head"].add(idx, 1.0, 'REPLACE')
N.animation_data.action = None
