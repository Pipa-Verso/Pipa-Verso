import bpy
arm = bpy.data.objects["Onca_rig"]; B = arm.data.bones
for l in "E":
    for a, b, c in (("braco", "antebraco", "mao"), ("coxa", "perna", "canela")):
        j = B[f"{a}.{l}"].head_local; w = B[f"{c}.{l}"].head_local; L = B[f"{a}.{l}"].length + B[f"{b}.{l}"].length
        print(a, "junta", tuple(round(x,3) for x in j), "alvo(rep)", tuple(round(x,3) for x in w), "dist", round((w - j).length, 3), "soma", round(L, 3), "conectado", B[f"{b}.{l}"].use_connect, B[f"{c}.{l}"].use_connect)
