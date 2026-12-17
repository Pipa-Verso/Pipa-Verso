# P05 — modo parcial SEM gerar de novo (24/11): prepara o remendo das cenas JÁ geradas, uma por vez.
# Saídas: patch_ops.txt (operações em coordenadas de MUNDO, iguais às do p05_aplicar3/4 na fonte) e patch_cenas.txt (cenas afetadas em lotes).
#   MOV|nome|x,y,z antigos|dx,dy,dz|ATIVAR?   → o objeto <nome>, <nome>_medio e <nome>_colisor naquele lugar (≤ 15 cm)
#   DEF|nome|a|b|s:dx,dy,dz;...               → malha nova do cabo (mesma deformação da fonte), gravada em Cenario/RedeEletrica/P05/
#   ORN|cx,cz|raio|dy                         → poste ornamental dentro dos pedaços Postes_ornamentais_c_* (mesh por célula)
#   LAMP|x,y,z antigos|raio|dx,dy,dz          → lâmpadas do DadosSetoresCidade (núcleo) presas a um poste mexido
import json, pickle, numpy as np, collections
f = lambda v: ",".join(f"{a:.4f}" for a in v)
p4 = json.load(open("plano4.json")); H = json.load(open("luz7.json")); orn = json.load(open("ornamentais.json"))
t = pickle.load(open("setores_rede.pkl", "rb"))
ops, nomes_pos = [], []
for r in H:
    d = np.array(r["para"]) - np.array(r["de"]); ops.append(f"MOV|{r['poste']}|{f(r['de'])}|{f(d)}|ATIVAR"); nomes_pos.append((r["poste"], r["de"], d))
for m in p4["movimentos"]:
    ops.append(f"MOV|{m['poste']}|{f(m['de'])}|{f(m['d'])}|"); nomes_pos.append((m["poste"], m["de"], np.array(m["d"])))
for d in p4["deformacoes"]:
    ops.append(f"DEF|{d['cabo']}|{f(d['a'])}|{f(d['b'])}|" + ";".join(f"{s:.4f}:{f(v)}" for s, v in d["ctrl"]))
W = None
lab = np.array(orn["lab"]); nornc = 0
for r in orn["res"]:
    if r["dif"] is not None and (r["dif"] > 1 or r["dif"] < -5):
        ops.append(f"ORN|{r['c'][0]:.3f},{r['c'][1]:.3f}|0.6|{-r['dif'] / 100:.4f}"); nornc += 1
for nome, de, d in nomes_pos:
    ops.append(f"LAMP|{f(de)}|2.5|{f(d)}")
open("patch_ops.txt", "w", encoding="utf-8").write("\n".join(ops) + "\n")
# cenas afetadas: onde estão os objetos (poste, cópia média, colisor) e os cabos
alvo_nome = {n for n, _, _ in nomes_pos} | {d["cabo"] for d in p4["deformacoes"]}
cenas = collections.Counter()
for o in t:
    base = o["nome"].replace("_medio", "").replace("_colisor", "")
    if base in alvo_nome or o["raiz_poste"] in alvo_nome or (o["nome"].startswith("Postes_ornamentais_c_")):
        cenas[o["cena"]] += 1
cenas["ReeloCity"] += 1   # núcleo: colisores e lâmpadas
lista = sorted(cenas, key=lambda c: (c != "ReeloCity", c))
lotes = [lista[i:i + 15] for i in range(0, len(lista), 15)]
with open("patch_cenas.txt", "w", encoding="utf-8") as fo:
    for i, l in enumerate(lotes): fo.write(f"LOTE {i+1}: " + " ".join(l) + "\n")
print("operações:", collections.Counter(o.split("|")[0] for o in ops), "| ornamentais:", nornc)
print("cenas:", len(lista), collections.Counter(c.split("_")[0] for c in lista), "| lotes de 15:", len(lotes))
