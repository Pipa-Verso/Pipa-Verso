exec(open("plano11.py",encoding="utf-8").read().split("# ---------------- 1)")[0])
for n in ["027","029","030","031","032","034","036","038","039","041","042","044","045","070","071"]:
    c="ReeloCityBairros/Bairro_Centro/Poste_"+n; d=T[c]; q=Point(d["x"],d["z"])
    pr=[(e[2], round(e[1],1)) for e in PEC if e[0].buffer(0.3).contains(q)]
    print(n, round(d["x"],1), round(d["z"],1), "chao", chao(d["x"],d["z"]), "dentro de:", pr[:2])
