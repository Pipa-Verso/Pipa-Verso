import bpy
arm = bpy.data.objects["Gato_rig"]; B = arm.data.bones
for l in "ED":
    print(l, "braco", round(B[f"braco.{l}"].length, 4), "antebraco", round(B[f"antebraco.{l}"].length, 4), "soma", round(B[f"braco.{l}"].length + B[f"antebraco.{l}"].length, 4),
          "| repouso ombro->punho", round((B[f"mao.{l}"].head_local - B[f"braco.{l}"].head_local).length, 4),
          "ombro", tuple(round(x, 3) for x in B[f"braco.{l}"].head_local), "punho", tuple(round(x, 3) for x in B[f"mao.{l}"].head_local), "escapula topo", tuple(round(x,3) for x in B[f"escapula.{l}"].head_local))
sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["andar"]
for f in range(0, 18, 2):
    sc.frame_set(f); bpy.context.view_layer.update(); P = arm.pose.bones
    o = P["braco.D"].head; pu = P["mao.D"].head; bo = P["dedosf.D"].head
    print(f"q{f:2d} D ombro {tuple(round(x,3) for x in o)} punho {tuple(round(x,3) for x in pu)} dist {(pu-o).length:.4f} bola {tuple(round(x,3) for x in bo)}")
