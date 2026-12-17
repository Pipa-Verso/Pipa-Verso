import bpy
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "MODO": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
f(VISTA="persp", FOTO="m_bulevar", POS=(-120, 27, 1.7), ALVO=(0, 27, 4))
f(VISTA="persp", FOTO="m_sul", POS=(0, -330, 140), ALVO=(0, -10, 10))
f(VISTA="persp", FOTO="m_norte", POS=(0, 330, 140), ALVO=(0, 10, 10))
f(VISTA="persp", FOTO="m_leste", POS=(330, 0, 140), ALVO=(10, 0, 10))
f(VISTA="persp", FOTO="m_oeste", POS=(-330, 0, 140), ALVO=(-10, 0, 10))
