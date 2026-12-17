# 17/10/2026: fotos dos formatos da missão 2.2 para o Eduardo aprovar (mesma luz e parede das fotos da pipa aprovada).
import bpy, os
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa"
codigo = open(PASTA + "/ver_pipa.py", encoding="utf-8").read().split('foto("p1_tres_pipas"')[0]   # só a luz, a parede e foto()
codigo = codigo.replace("/cap2/pipa/fotos\"", "/cap2/pipa/fotos_formatos\"")
g = {"__name__": "__fila__", "bpy": bpy}; exec(codigo, g); foto = g["foto"]
p = bpy.data.objects["Parede_foto"]; p.location = (1.6, 0.35, 1.3); p.scale = (9, 3.2, 1)
X = {n: -2.25 + 0.9 * k for k, n in enumerate(("cf", "cg", "pf", "pg", "rf", "rg"))}
E = {n: 3.6 + 0.8 * k for k, n in enumerate(("varetas", "cruz", "armacao", "papel"))}
foto("f1_seis_pipas", (-0.0, -6.2, 1.6), (0.0, 0, 1.45), 40)
foto("f2_classica_fina_e_grossa", ((X["cf"] + X["cg"]) / 2, -1.6, 2.25), ((X["cf"] + X["cg"]) / 2, 0, 2.2), 45)
foto("f3_comprida", ((X["pf"] + X["pg"]) / 2, -1.7, 2.3), ((X["pf"] + X["pg"]) / 2, 0, 2.25), 45)
foto("f4_raia", ((X["rf"] + X["rg"]) / 2, -1.6, 2.25), ((X["rf"] + X["rg"]) / 2, 0, 2.2), 45)
foto("f5_raia_perto", (X["rf"] - 0.12, -0.75, 2.35), (X["rf"], 0, 2.22), 50)
foto("f6_raia_cruzamento_tras", (X["rf"] + 0.05, 0.16, 2.24), (X["rf"], 0, 2.22), 60, 4.0)
foto("f7a_cruzamento_vareta_fina", (X["cf"] + 0.05, 0.16, 2.34), (X["cf"], 0, 2.32), 60, 4.0)
foto("f7b_cruzamento_vareta_grossa", (X["cg"] + 0.05, 0.16, 2.34), (X["cg"], 0, 2.32), 60, 4.0)
foto("f8_etapas_construcao", ((E["varetas"] + E["papel"]) / 2 + 0.15, -3.6, 2.2), ((E["varetas"] + E["papel"]) / 2 + 0.15, 0, 2.2), 45)
foto("f9_etapa_cruz_perto", (E["cruz"] + 0.04, -0.35, 2.25), (E["cruz"], 0, 2.22), 50)
print(sorted(os.listdir(PASTA + "/fotos_formatos")))
