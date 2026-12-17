import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; car = bpy.data.objects["carretel_manivela"]; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions["recolher_pipa_APROVADA"]
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
sc.frame_set(0); C = car.matrix_world @ Vector((0, 0, 0.049))
for fr in range(0, 18):
    sc.frame_set(fr); s = ""
    for n in ("LeftHand", "RightHand"):
        d = G.matrix_world @ G.pose.bones[n].head - C
        s += f" {n[0]}(dir {-d.dot(L):.3f} fr {d.dot(F):.3f} cima {d.dot(U):.3f})"
    print(fr, s)
# comprimentos de osso (para comparar com o avatar do jogo)
for n in ("LeftArm", "LeftForeArm", "LeftHand"):
    print(n, round(G.pose.bones[n].length, 4))
print("ombros", round((G.matrix_world @ G.pose.bones["LeftArm"].head - G.matrix_world @ G.pose.bones["RightArm"].head).length, 4))
