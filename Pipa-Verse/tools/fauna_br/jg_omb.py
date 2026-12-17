exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
print("ombros x", round((MW @ P["Shoulder_L_0144"].head).x, 3), round((MW @ P["Shoulder_R_0112"].head).x, 3), "| largura do peito na malha:", round(max(abs((g.matrix_world @ v.co).x) for v in g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh().vertices if -0.45 < (g.matrix_world @ v.co).y < -0.25), 3))
