# P05 (passo I, 24/11): pente fino — todo poste LIGADO com o pé fora do chão real (> 1 cm no ar ou > 1 cm enterrado) desce/sobe só na
# vertical até o chão (pente_final.json, chão por chao3.py). Os cabos presos nele acompanham: a ponta presa anda o mesmo dy (a fixação
# anda junto com o poste). Saída: plano4.json e plano4_unity.txt (MOV + DEF), aplicado pelo p05_aplicar4.cs.
import io, contextlib, json, numpy as np, collections
src = open("censo_depois.py", encoding="utf-8").read().split("# ---------- censo DEPOIS")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
cabos, antes = ns["cabos"], ns["antes_real"]
pf = json.load(open("pente_final.json"))
mover = [x for x in pf if x["dif_cm"] is not None and (x["dif_cm"] > 1.0 or x["dif_cm"] < -5.0) and "_c_" not in x["poste"]]   # no ar > 1 cm; enterrado > 5 cm (até 5 cm = chumbado, como o projeto da rede: concreto 2 cm abaixo do pé)
# casos que não são "poste fora do chão" (conferidos à mão): nenhum por enquanto
from chao3 import chao
# postes a ~6 m do chão de baixo, mas a 1–1,75 m do patamar de cima onde estão os vizinhos (R1 puxou para fora da borda): andam até o patamar
LADO = {"Poste_RE_0436": (-114.87, 360.69), "PosteEnergia_LN_040": (40.551, 312.388)}
movs, ctrl, porposte = [], collections.defaultdict(dict), {}
for x in mover:
    k = x["poste"] + "@" + x["cena"]
    if x["poste"] in LADO:
        px, py, pz = x["pe"]; q = np.array(LADO[x["poste"]]); v = q - [px, pz]; q = q + v / np.linalg.norm(v) * (0.3 if x['poste'] == 'Poste_RE_0436' else 0.0)
        yc, nc = chao(q[0], q[1], py + 0.6); d = np.array([q[0] - px, yc - py, q[1] - pz])
        porposte[k] = d; movs.append(dict(tipo="I_pe_no_chao", poste=x["poste"], cena=x["cena"], pe=x["pe"], chao=yc, chao_nome=nc, dif_cm=x["dif_cm"], d=d.round(4).tolist(), dy=round(float(d[1]), 4), obs="levado ao patamar dos vizinhos"))
        continue
    dy = -x["dif_cm"] / 100.0; porposte[k] = np.array([0.0, dy, 0.0])
    movs.append(dict(tipo="I_pe_no_chao", poste=x["poste"], cena=x["cena"], pe=x["pe"], chao=x["chao"], chao_nome=x["chao_nome"], dif_cm=x["dif_cm"], d=[0.0, round(dy, 4), 0.0], dy=round(dy, 4)))
n_cab = 0
for k, d in porposte.items():   # postes no lugar novo, para achar a fixação exata
    if k in ns["postes"]: ns["mover"](ns["postes"][k], np.array(d))
ns["montar"]()
for r in antes:
    if r["d"] < 3.0 and r["poste"] in porposte:
        c = cabos[r["ci"]]; sp = np.clip(ns["s_de"](c, c["W"]), 0, 1); sel = sp < 0.003 if r["s"] == 0.0 else sp > 0.997
        e2 = c["W"][sel].mean(0) if sel.any() else r["e"]   # ponta = média dos vértices da ponta (a mesma régua do aplicador)
        q, dq = ns["fixacao"](r["poste"], e2 + porposte[r["poste"]])
        ctrl[r["ci"]][r["s"]] = (q - e2) if q is not None else porposte[r["poste"]]; n_cab += 1
f = lambda v: ",".join(f"{a:.4f}" for a in v)
L = []
for m in movs:
    o = [o for o in ns["t"] if o["nome"] == m["poste"] and o["cena"] == m["cena"] and o["raiz_poste"] == o["nome"]][0]["W"][:3, 3]
    m["de"] = o.round(4).tolist(); L.append(f"MOV|I_pe_no_chao|{m['poste']}|{f(o)}|{f(m['d'])}")
defs = []
for ci, cc in ctrl.items():
    c = cabos[ci]; defs.append(dict(cabo=c["nome"], raiz=c["rf"], cena=c["cena"], a=c["a"].round(4).tolist(), b=c["b"].round(4).tolist(), ctrl=[[float(s), cc[s].round(4).tolist()] for s in sorted(cc)]))
    L.append(f"DEF|{c['nome']}|{f(c['a'])}|{f(c['b'])}|" + ";".join(f"{s:.4f}:{f(cc[s])}" for s in sorted(cc)))
json.dump(dict(movimentos=movs, deformacoes=defs), open("plano4.json", "w"), indent=1)
open("plano4_unity.txt", "w", encoding="utf-8").write("\n".join(L) + "\n")
print("postes a assentar:", len(movs), "| no ar:", sum(1 for m in movs if m["dif_cm"] > 0), "| enterrados:", sum(1 for m in movs if m["dif_cm"] < 0),
      "| pontas de cabo que acompanham:", n_cab, "em", len(defs), "cabos | maior |dy|:", max((abs(m["dy"]) for m in movs), default=0)); print([m for m in movs if "obs" in m])
