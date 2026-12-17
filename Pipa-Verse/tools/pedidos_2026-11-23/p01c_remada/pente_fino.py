# P01c: pente fino de membro × corpo nas OUTRAS ações de skate do arquivo (só lê), com o avatar calçado: mão/braço × tronco,
# braço × braço, perna × perna (colisao.py) e mão/braço × pernas. Saída: pente_fino.json (por ação: quadros com vértice dentro e mm).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json, time
nomes = sorted(a.name for a in bpy.data.actions if (a.name + "_skate") in bpy.data.actions and "_v2" not in a.name and not a.name.startswith(("xl_remar", "xl_andar_APROVADA")) or a.name == "xl_andar_APROVADA_ANTES_PES")
nomes = [n for n in nomes if n in bpy.data.actions and (n + "_skate") in bpy.data.actions]
print(len(nomes), "ações"); res = {}; t0 = time.time()
for nome in nomes:
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
    n = int(a.frame_range[1]) + 1; passo = 1 if n <= 120 else 3; r = {"quadros": n, "passo": passo, "pares": {}}
    for f in range(0, n, passo):
        sc.frame_set(f); upd(); vs = _malha(); arvP = BVHTree.FromPolygons(vs, _POL_PERNAS)
        for mb in _RAIZ:
            m = medir_membro(mb, vs)
            for alvo, (pen, nrm, cont, fundo) in m.items():
                if cont:
                    k = mb + " x " + ("tronco" if alvo == "corpo" else "outro membro"); d = r["pares"].setdefault(k, {"q": [], "pior_mm": 0.0, "pior_q": f, "vert": 0})
                    d["q"].append(f); d["vert"] = max(d["vert"], cont)
                    if pen * 1000 > d["pior_mm"]: d["pior_mm"] = round(pen * 1000, 1); d["pior_q"] = f
        for l in ("Left", "Right"):
            dd, den, pv, pn = braco_x_pernas(l, vs, arvP)
            if den:
                k = "braco_" + l + " x pernas"; d = r["pares"].setdefault(k, {"q": [], "pior_mm": 0.0, "pior_q": f, "vert": 0})
                d["q"].append(f); d["vert"] = max(d["vert"], den)
                if -dd * 1000 > d["pior_mm"]: d["pior_mm"] = round(-dd * 1000, 1); d["pior_q"] = f
    res[nome] = r
    print(nome, n, "q |", "; ".join(f"{k}: {len(v['q'])} q, pior {v['pior_mm']} mm (q{v['pior_q']}, {v['vert']} vért.)" for k, v in r["pares"].items()) or "limpa")
json.dump(res, open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/pente_fino.json", "w"), indent=0)
print("tempo", round(time.time() - t0), "s")
