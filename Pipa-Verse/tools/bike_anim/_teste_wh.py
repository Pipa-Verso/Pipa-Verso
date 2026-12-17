import math
GEN = "D:/Pipa Verse/Pipa-Verse/tools/bike_anim/bmx_manobras.py"
SRC = compile(open(GEN, encoding="utf-8").read(), "bmx_manobras.py", "exec")
CASOS = [
    ("wheelie_andando", "A 0.18/0.90 inc .85", {"QUAD": lambda f: (0.18 + 0.006 * math.sin(4 * math.pi * f / 36), 0.90), "INC": lambda f: 0.85}, [5, 8, 23, 26]),
    ("wheelie_andando", "B 0.20/0.92 inc 1.0", {"QUAD": lambda f: (0.20 + 0.006 * math.sin(4 * math.pi * f / 36), 0.92), "INC": lambda f: 1.0}, [5, 8, 23, 26]),
]
for man, rot, rt, qs in CASOS:
    print(f"########## {man} {rot}")
    g = {"__name__": "__teste__", "bpy": bpy, "MANOBRA_G": man, "RT_G": rt, "TESTE_G": qs}
    try:
        exec(SRC, g)
    except RuntimeError as e:
        if "TESTE_FIM" not in str(e): raise
