import bpy
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/uniao/foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "COR": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
f(VISTA="persp", FOTO="lago_perto", MODO="MATERIAL", POS=(-150, -95, 14), ALVO=(-275, -200, 2))
f(VISTA="persp", FOTO="lago_alto", MODO="MATERIAL", POS=(-120, -60, 90), ALVO=(-280, -210, 0))
f(VISTA="topo", FOTO="floresta_topo", MODO="SOLID", ESCALA=1700, CENTRO=(270, 135))
