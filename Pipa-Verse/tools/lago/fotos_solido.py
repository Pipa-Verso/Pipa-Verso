import bpy
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/lago/foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "COR": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
f(VISTA="persp", FOTO="v4_solido_riacho", MODO="SOLID", COR="SINGLE", POS=(-120, -300, 40), ALVO=(-150, -400, 15))
f(VISTA="persp", FOTO="v4_solido_foz", MODO="SOLID", COR="SINGLE", POS=(-100, -270, 12), ALVO=(-125, -320, 2))
