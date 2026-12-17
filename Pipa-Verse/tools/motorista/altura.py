import bpy
from mathutils import Vector
o = bpy.data.objects["Default"]; G = bpy.data.objects["Genies"]
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world
zs = [(M @ v.co).z for v in me.vertices]; print("altura do avatar em repouso: %.4f m (pés %.4f)" % (max(zs) - min(zs), min(zs))); ev.to_mesh_clear()
for t in G.animation_data.nla_tracks: t.mute = False
