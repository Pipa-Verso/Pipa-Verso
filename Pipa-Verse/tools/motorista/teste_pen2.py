import bpy
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
bpy.app.driver_namespace["clipes_motorista"] = ["__nenhum__"]
g = {"__name__": "__x__", "bpy": bpy}; exec(compile(open(D + r"\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), g)
bpy.app.driver_namespace["clipes_motorista"] = None
G = g["G"]; G.animation_data.action = None
for o in [G] + list(g["PECA"].values()):
    for t in o.animation_data.nla_tracks: t.mute = True
for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca"):
    o = g["PECA"][k]
    if o.animation_data: o.animation_data.action = None
g["colocar_pe_sem_entrar"] = g["colocar_pe"]                       # jeito antigo, só para medir
for nome, q in (("dirigir", 30), ("frear", 30), ("troca", 20)):
    est = g["troca"](1, 2)(q) if nome == "troca" else g["CLIPES"][f"{nome}_chevette"][1](q)
    g["quadro"](q / 60, est)
    print("ANTIGO", nome, "q", q, "pé dir entra %.1f mm, pé esq entra %.1f mm" % (g["penetracao"]("Right")[0] * 1000, g["penetracao"]("Left")[0] * 1000))

for o in [G] + list(g["PECA"].values()):
    for t in o.animation_data.nla_tracks: t.mute = False
