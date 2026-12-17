import bpy, numpy as np
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; nv = len(M.data.vertices); sc = bpy.context.scene
for t in R.animation_data.nla_tracks: t.mute = True
def coords():
    ev = M.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh(); a = np.empty(nv * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
R.animation_data.action = None
for pb in R.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update(); c = coords()
co = np.empty(nv * 3); M.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
dif = np.linalg.norm(c - co, axis=1); i = int(np.argmax(dif))
print("repouso: diferença máx malha deformada x original (mm)", round(dif.max() * 1000, 2), "vértice", i, "pos", co[i].round(3))
print("grupos do vértice", [(M.vertex_groups[g.group].name, round(g.weight, 3)) for g in M.data.vertices[i].groups])
print("soma pesos >1.01:", sum(1 for v in M.data.vertices if sum(g.weight for g in v.groups) > 1.01), " <0.99:", sum(1 for v in M.data.vertices if 0 < sum(g.weight for g in v.groups) < 0.99))
for n in ("LeftHandIndex1", "LeftHandIndex2"):
    pb = R.pose.bones[n]; print(n, "basis", [round(x, 3) for x in pb.rotation_quaternion], "parent", pb.parent.name)
for t in R.animation_data.nla_tracks: t.mute = False
