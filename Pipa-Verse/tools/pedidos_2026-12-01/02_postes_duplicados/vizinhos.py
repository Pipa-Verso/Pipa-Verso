import json, numpy as np, collections
from scipy.spatial import cKDTree
P = json.load(open("postes.json", encoding="utf-8"))
ENE = {"RE","RE_I08c","LN_antiga","LN_I08c","Vila_antiga"}
E = [p for p in P if p["classe"] in ENE]
XY = np.array([[p["x"], p["z"]] for p in E]); kd = cKDTree(XY)
for cl in ["Vila_antiga","LN_antiga"]:
    print("\n==", cl)
    for i,p in enumerate(E):
        if p["classe"]!=cl: continue
        d, j = kd.query([p["x"],p["z"]], k=6)
        viz = [(E[k]["nome"], E[k]["classe"], round(dd,1)) for dd,k in zip(d[1:],j[1:]) if dd<15]
        print(f'{p["nome"]:22s} ({p["x"]:7.1f},{p["z"]:7.1f}) y{p["y"]:5.1f}', viz)
