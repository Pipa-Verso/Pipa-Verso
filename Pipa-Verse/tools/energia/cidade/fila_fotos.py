import bpy, json
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\foto_lib.py", encoding="utf-8").read())
R = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\rede_nova.json", encoding="utf-8"))
Q = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\cidade\quadros_postes.json"))
t = [i for i in R["trafos"] if not R["postes"][i]["canteiro"] and 250 < R["postes"][i]["x"] < 500 and 250 < R["postes"][i]["y"] < 500][0]
c = [i for i, p in enumerate(R["postes"]) if p["canteiro"] and 300 < p["x"] < 450 and abs(p["y"] - 188) < 6][0]
pt, pc = Q[t]["p"], Q[c]["p"]
for nome, alvo, dist, pitch, yaw, lente in (
    ("01_geral", (420, 260, 0), 1100, 48, 15, 35),
    ("02_rua_centro", (pt[0], pt[1], pt[2] + 7), 45, 72, 210, 35),
    ("03_trafo_luminaria", (pt[0], pt[1], pt[2] + 8), 9, 82, 120, 50),
    ("04_avenida_canteiro", (pc[0], pc[1], pc[2] + 6), 45, 80, 70, 35),
    ("05_linha_torres", (960, 680, 25), 300, 75, 215, 35),
    ("06_torre_perto", (930, 668, 38), 40, 85, 250, 35),
    ("07_subestacao", (812, 608, 3), 85, 58, 200, 35),
    ("08_subestacao_trafos", (812, 612, 4), 32, 70, 150, 35)):
    print(foto(nome, alvo, dist, pitch, yaw, lente))
foto("01_geral", (420, 260, 0), 1100, 48, 15, 35)   # deixa a tela do Blender na vista geral
