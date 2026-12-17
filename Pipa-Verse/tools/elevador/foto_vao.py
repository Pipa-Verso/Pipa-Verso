import sys, bpy, json; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
t = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/elevador/torres.json", encoding="utf-8"))
for k, d in t.items():
    n = k.split("_")[1]
    if n not in ("T3", "T1", "T8"): continue
    e = [p for nm, p in d["pecas"].items() if nm.startswith("EscadaMao")][0]
    x = (e["min"][0] + e["max"][0]) / 2; y = (e["min"][1] + e["max"][1]) / 2; z = e["max"][2]
    foto_lib.foto(f"vao_{n}", (x, y, z + 0.8), 7, 0 if n != "T1" else 90, 35, lente=28)
