import bpy
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
arm = bpy.data.objects["Gato_rig"]; arm.animation_data.action = bpy.data.actions["deitar"]; sc = bpy.context.scene
for f in range(0, 41, 2):
    sc.frame_set(f); bpy.context.view_layer.update(); P = arm.pose.bones; d = distorcao()
    qj = {l: round((P[f"coxa.{l}"].head - P[f"canela.{l}"].head).length * 100, 1) for l in "ED"}
    print(f"q{f:2d} quadril z {P['coxa.E'].head.z:.3f} | quadril→jarrete cm {qj} | esmagadas {d['esmagadas<0.6']} esticadas {d['esticadas>1.5']} máx {d['max']}")
