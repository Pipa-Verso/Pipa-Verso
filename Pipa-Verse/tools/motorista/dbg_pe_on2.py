import bpy
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
P = lambda b: G.matrix_world @ G.pose.bones[b].head - O
A, B, C = P("RightUpLeg"), P("RightLeg"), P("RightFoot")
print("perna: coxa %.3f canela %.3f quadril->tornozelo %.3f" % ((B - A).length, (C - B).length, (C - A).length))
for b in ("RightLeg", "RightFoot", "RightToeBase", "RightToe_End") if "RightToe_End" in G.pose.bones else ("RightLeg", "RightFoot", "RightToeBase"): print(b, tuple(round(x, 3) for x in P(b)))
print("joelhos z", round(P("RightLeg").z, 3), round(P("LeftLeg").z, 3))
