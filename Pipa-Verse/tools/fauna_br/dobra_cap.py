import bpy, math
from mathutils import Vector as V
OBJ_D = "Capivara"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
arm = bpy.data.objects["Capivara_rig"]; R = math.radians
for c in bpy.data.collections: c.hide_viewport = (c.name != "Capivara_jogo")
for pb in arm.pose.bones: pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
P = arm.pose.bones
P["pescoco"].rotation_euler = (R(30), 0, 0); P["cabeca"].rotation_euler = (R(15), 0, R(20))
P["braco.E"].rotation_euler = (R(-45), 0, 0); P["antebraco.E"].rotation_euler = (R(70), 0, 0); P["mao.E"].rotation_euler = (R(30), 0, 0)
P["coxa.D"].rotation_euler = (R(25), 0, 0); P["perna.D"].rotation_euler = (R(-35), 0, 0); P["canela.D"].rotation_euler = (R(25), 0, 0)
bpy.context.view_layer.update()
print("patas traseiras", distorcao(("coxa", "perna", "canela", "dedost"))); print("patas dianteiras", distorcao(("braco", "antebraco", "mao", "dedosf"))); print("pescoço/cabeça", distorcao(("pescoco", "cabeca")))
arm.hide_set(True); OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("lado", "tres4", "baixo", "outro"):
    COL = "Capivara_jogo"; VISTA = v; NOME = f"cap_dobra_{v}"; OBJS = ["Capivara"]; FIXO = (V((-0.25, -0.62, 0.0)), V((0.25, 0.47, 0.63)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0)
