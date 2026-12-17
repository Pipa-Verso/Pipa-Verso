import bpy, math
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
bpy.app.driver_namespace["clipes_motorista"] = ["__nenhum__"]
g = {"__name__": "__x__", "bpy": bpy}; exec(compile(open(D + r"\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), g)
bpy.app.driver_namespace["clipes_motorista"] = None
G = g["G"]; G.animation_data.action = None; P = g["P"]; O = g["O"]
orig = g["mao_direita_para"]
def espia(alvo, Rm):
    print("   alvo", tuple(round(x, 3) for x in alvo - O), "ombro", tuple(round(x, 3) for x in P("RightArm") - O))
    orig(alvo, Rm)
    print("   cotovelo", tuple(round(x, 3) for x in P("RightForeArm") - O), "punho", tuple(round(x, 3) for x in P("RightHand") - O))
g["mao_direita_para"] = espia
est = g["troca"](3, 4)
for q in (28, 29, 30, 31):
    print("q", q, est(q)["mao_dir"]); g["quadro"](q / 60.0, est(q))
