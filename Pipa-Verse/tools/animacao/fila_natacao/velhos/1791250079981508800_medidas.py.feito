import bpy
G = bpy.data.objects["Genies"]; G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
def P(b): return (G.matrix_world @ G.pose.bones[b].matrix).translation
O = G.matrix_world.translation
hip = P("Hips").z - O.z; ombro = P("LeftArm").z - O.z; cab = P("Head").z - O.z
print("repouso: quadril %.3f ombro %.3f cabeca %.3f (acima da origem/pes)" % (hip, ombro, cab))
print("boiar: agua = ombro - 0,10 = %.3f acima da origem" % (ombro - 0.10))
print("nadar: agua = quadril + 0,10 = %.3f acima da origem; quadril/ombro %.3f" % (hip + 0.10, hip / ombro))
