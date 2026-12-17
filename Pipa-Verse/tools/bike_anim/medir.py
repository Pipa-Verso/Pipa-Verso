import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
W = G.matrix_world; O = W.translation.copy(); O.z = 0
def P(b): return W @ G.pose.bones[b].head
print("Genies origem", tuple(round(v, 3) for v in O))
for b in ("Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "LeftArm", "LeftForeArm", "LeftHand", "Head"):
    p = P(b) - O; print(f"{b:12s} x {p.x:+.3f} y {p.y:+.3f} z {p.z:+.3f}")
coxa = (P("LeftLeg") - P("LeftUpLeg")).length; canela = (P("LeftFoot") - P("LeftLeg")).length
braco = (P("LeftForeArm") - P("LeftArm")).length + (P("LeftHand") - P("LeftForeArm")).length
print(f"coxa {coxa:.3f} canela {canela:.3f} perna {coxa + canela:.3f} braço {braco:.3f}")
H = bpy.data.objects["Handler_Part"]; me = H.data; M = H.matrix_world
for lado, s in (("E(+x)", 1), ("D(-x)", -1)):
    vs = [M @ v.co for v in me.vertices if s * (M @ v.co).x > 0.17]
    c = sum(vs, Vector()) / len(vs)
    print("manopla", lado, tuple(round(v, 3) for v in c), "n", len(vs))
C = bpy.data.objects["Crankset"]; print("pedivela centro", tuple(round(v, 3) for v in C.matrix_world.translation))
for n in ("Pendal_Left", "Pendal_R"):
    o = bpy.data.objects[n]; cs = [o.matrix_world @ Vector(c) for c in o.bound_box]; c = sum(cs, Vector()) / 8
    print(n, "centro", tuple(round(v, 3) for v in c), "raio", round((c - C.matrix_world.translation).yz.length, 3) if False else round(Vector((0, c.y - C.matrix_world.translation.y, c.z - C.matrix_world.translation.z)).length, 3))
S = bpy.data.objects["Saddle"]; vs = [S.matrix_world @ v.co for v in S.data.vertices]; top = max(v.z for v in vs)
topo = [v for v in vs if v.z > top - 0.02]; ct = sum(topo, Vector()) / len(topo)
print("selim topo", tuple(round(v, 3) for v in ct))
