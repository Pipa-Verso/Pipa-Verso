import math
GEN = "D:/Pipa Verse/Pipa-Verse/tools/bike_anim/bmx_manobras.py"
SRC = compile(open(GEN, encoding="utf-8").read(), "bmx_manobras.py", "exec")
_KP = [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]
_INC2 = [(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 0.6), (23, 0.25), (26, 0.25), (31, 0.7), (33, 1.1), (41, 1.0)]
_LAT = [(0, 0.0), (17, 0.0), (22, -0.06), (26, -0.06), (31, 0.0), (41, 0.0)]
_LAT2 = [(0, 0.0), (17, 0.0), (22, -0.06), (27, -0.06), (32, 0.0), (51, 0.0)]
_LAT = [(0, 0.0), (17, 0.0), (22, -0.09), (26, -0.09), (31, 0.0), (41, 0.0)]
_LATT = [(0, 0.0), (17, 0.0), (23, 0.05), (27, 0.05), (32, 0.0), (51, 0.0)]
_CAMR = {"Left": [(0.0, 0.0, 0.0), (0.15, -0.08, 0.18)], "Right": [(0.0, 0.0, 0.0), (-0.20, 0.06, 0.12)]}
CASOS = [
    ("whiplash", "perna alta .55", {"SOBE_MAX": 0, "PE_CAMINHO": {"Left": [(0.0, 0.0, 0.0), (0.16, -0.38, 0.12), (0.20, -0.30, 0.55), (0.16, -0.38, 0.12)]}}, [21, 30, 40, 50, 58]),
    ("whiplash", "perna alta .45 frente", {"SOBE_MAX": 0, "PE_CAMINHO": {"Left": [(0.0, 0.0, 0.0), (0.16, -0.38, 0.12), (0.18, -0.50, 0.45), (0.16, -0.38, 0.12)]}}, [21, 30, 40, 50, 58]),
]
for man, rot, rt, qs in CASOS:
    print(f"########## {man} {rot}")
    g = {"__name__": "__teste__", "bpy": bpy, "MANOBRA_G": man, "RT_G": rt, "TESTE_G": qs}
    try:
        exec(SRC, g)
    except RuntimeError as e:
        if "TESTE_FIM" not in str(e): raise
