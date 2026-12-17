import bpy
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/uniao/foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "MODO": "SOLID", "COR": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
f(VISTA="topo", FOTO="conf_topo", ESCALA=1500, CENTRO=(370, 235))
f(VISTA="persp", FOTO="conf_persp", POS=(370, -700, 480), ALVO=(370, 220, 0))
f(VISTA="persp", FOTO="conf_vila", POS=(60, -330, 140), ALVO=(0, 0, 5))
f(VISTA="persp", FOTO="conf_vila_leste", POS=(300, -60, 60), ALVO=(80, -10, 5))
