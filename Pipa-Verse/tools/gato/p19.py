# compara a distorção: pose deitada anterior (patas ao lado) x atual
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\distorcao.py", encoding="utf-8").read())
arm = bpy.data.objects["Gato_rig"]
for nome in ("andar_APROVADA", "sentado_APROVADA", "deitado"):
    arm.animation_data.action = bpy.data.actions[nome]; bpy.context.scene.frame_set(0); bpy.context.view_layer.update()
    print(nome, "traseiras", distorcao())
arm.animation_data.action = None
