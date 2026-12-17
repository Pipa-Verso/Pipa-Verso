# P05: plano.json -> plano_unity.txt (texto simples para o p05_aplicar.cs). Coordenadas de mundo do jogo.
import json
p = json.load(open("plano.json")); L = []
f = lambda v: ",".join(f"{x:.4f}" for x in v)
junta = {}
for m in p["movimentos"]:
    if m["tipo"] == "B_o12g_volta": continue   # o B é feito desfazendo o override do prefab
    k = (m["poste"], m["cena"])
    if k in junta: junta[k]["tipo"] += "+" + m["tipo"]; junta[k]["para"] = m["para"]
    else: junta[k] = dict(m)
for m in junta.values():
    d = [m["para"][i] - m["de"][i] for i in range(3)]
    L.append(f"MOV|{m['tipo']}|{m['poste']}|{f(m['de'])}|{f(d)}")
for d in p["deformacoes"]:
    L.append(f"DEF|{d['cabo']}|{f(d['a'])}|{f(d['b'])}|" + ";".join(f"{s:.4f}:{f(v)}" for s, v in d["ctrl"]))
open("plano_unity.txt", "w", encoding="utf-8").write("\n".join(L) + "\n"); print(len(L), "linhas")
