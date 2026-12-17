import bpy
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/uniao/foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy}; g.update(k); exec(compile(CODE, "f", "exec"), g)
f(VISTA="topo", FOTO="cidade_topo", MODO="SOLID", ESCALA=1800, CENTRO=(10, 115))
f(VISTA="persp", FOTO="cidade_sul", MODO="SOLID", POS=(0, -900, 420), ALVO=(0, 200, 0))
f(VISTA="topo", FOTO="enc_vila", MODO="SOLID", ESCALA=360, CENTRO=(0, 100))
f(VISTA="topo", FOTO="enc_laje", MODO="SOLID", ESCALA=260, CENTRO=(250, 90))
f(VISTA="topo", FOTO="enc_praca_parque", MODO="SOLID", ESCALA=260, CENTRO=(-260, 200))
f(VISTA="topo", FOTO="enc_centro_arena", MODO="SOLID", ESCALA=320, CENTRO=(220, 350))
