import bpy, math
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\pipa_anim\polegar.py", encoding="utf-8").read().split('print("antes"')[0]
exec(src)
acao = G.animation_data.action
for ang in (40, 45, 50):
    # sobrescreve a curva do polegar só neste teste (sem gravar chave): tira a ação, põe a pose do quadro 0 e mexe no polegar
    sc.frame_set(0); G.animation_data.action = None
    G.pose.bones["LeftHandThumb1"].rotation_euler = (math.radians(ang), 0, 0); bpy.context.view_layer.update()
    print(ang, pior())
    G.animation_data.action = acao
sc.frame_set(0)
for t3 in (-10, -20):
    sc.frame_set(0); G.animation_data.action = None
    G.pose.bones["LeftHandThumb1"].rotation_euler = (math.radians(35), 0, 0)
    G.pose.bones["LeftHandThumb3"].rotation_euler = (math.radians(t3), 0, 0); bpy.context.view_layer.update()
    print("t3", t3, pior())
    G.animation_data.action = acao
sc.frame_set(0)
