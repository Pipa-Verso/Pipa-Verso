import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
def P(b): return (G.matrix_world @ G.pose.bones[b].matrix).translation
def T(b): return G.matrix_world @ G.pose.bones[b].tail
O = G.matrix_world.translation
for b in ("Hips","Spine","Spine1","Spine2","Neck","Head","LeftShoulder","LeftArm","LeftForeArm","LeftHand","LeftHandMiddle3","LeftUpLeg","LeftLeg","LeftFoot","LeftToeBase"):
    print(b, tuple(round(x,3) for x in (P(b)-O)))
print("toe tail", tuple(round(x,3) for x in (T("LeftToeBase")-O)), "head tail", tuple(round(x,3) for x in (T("Head")-O)))
print("braco", (P("LeftForeArm")-P("LeftArm")).length, (P("LeftHand")-P("LeftForeArm")).length, (T("LeftHandMiddle3")-P("LeftHand")).length)
dg = bpy.context.evaluated_depsgraph_get(); M = bpy.data.objects["Default"]; me = M.evaluated_get(dg).to_mesh()
zs = [(M.matrix_world @ v.co) for v in me.vertices]; print("malha zmin %.3f zmax %.3f ymin %.3f ymax %.3f xmin %.3f xmax %.3f" % (min(v.z for v in zs)-O.z, max(v.z for v in zs)-O.z, min(v.y for v in zs), max(v.y for v in zs), min(v.x for v in zs), max(v.x for v in zs)))
M.evaluated_get(dg).to_mesh_clear(); print("O", tuple(O), "rot", tuple(G.matrix_world.to_euler()))
print([pb.name for pb in G.pose.bones if "Bind" not in pb.name and "Hand" not in pb.name])
