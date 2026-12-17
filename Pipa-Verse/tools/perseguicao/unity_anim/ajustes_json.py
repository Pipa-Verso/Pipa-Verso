# 12/11/2026: põe no tools/perseguicao/unity/Resources/perseguicao_pipa.json os números das animações APROVADAS medidos no Unity
# (unity_caes_aplicar.json: velocidade do clipe por raça, pipa presa na mandíbula, boca segurando a vareta) e os do Blender para a
# pipa na mão do morador (dados/morador_correr_pipa.json, referencial da mão).
import json
D = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/"
cfg_p = D + "unity/Resources/perseguicao_pipa.json"
cfg = json.load(open(cfg_p, encoding="utf-8"))
u = json.load(open(D + "unity_anim/unity_caes_aplicar.json", encoding="utf-8"))
V3 = lambda a: {"x": a[0], "y": a[1], "z": a[2]}
Q4 = lambda a: {"x": a[0], "y": a[1], "z": a[2], "w": a[3]}
cp = cfg["caoPipa"]
cp["galopes"] = [{"raca": g["raca"], "estado": g["estado"], "v": g["v"]} for g in u["galopes"]]
cp["bocaPipa"] = [{"raca": b["raca"], "estado": b["estado"], "v": b["v"], "pos": V3(b["pos"]), "rot": Q4(b["rot"]),
                   "boca": [{"osso": o["osso"], "pos": V3(o["pos"]), "rot": Q4(o["rot"])} for o in b["boca"]]} for b in u["bocaPipa"]]
cp["galopeVelMin"] = 3.0
m = json.load(open(D + "unity_anim/dados/morador_correr_pipa.json", encoding="utf-8"))["quadros"][0]
la = cfg["ladrao"]
la["correrPipaClipe"] = "AnimacoesJogadorGenies/morador_correr_pipa"
la["correrPipaApoio"] = {"x": 0.0, "y": 0.2}
la["maoPipaAncora"] = V3([round(x, 5) for x in m["anc"]]); la["maoPipaCima"] = V3([round(x, 5) for x in m["cima"]])
la["maoPipaCostas"] = V3([round(x, 5) for x in m["costas"]]); la["maoPipaComp"] = round(m["mao_comp"], 5)
cfg["_leia"] = cfg["_leia"].split(" | 12/11")[0] + " | 12/11/2026: galopes/bocaPipa/maoPipa = animacoes APROVADAS (perseguicao_APROVADA_2026-11-12.blend), medidas em tools/perseguicao/unity_anim"
json.dump(cfg, open(cfg_p, "w", encoding="utf-8"), indent=2, ensure_ascii=False)
print("galopes", [(g["raca"], g["v"]) for g in cp["galopes"]], "| bocaPipa", [(b["raca"], b["v"], len(b["boca"])) for b in cp["bocaPipa"]], "| mão", la["maoPipaAncora"], la["maoPipaComp"])
