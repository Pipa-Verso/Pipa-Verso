# I08c: i08c_plano.json -> i08c_plano_unity.txt (o que o i08c_aplicar.cs lê). Coordenadas Unity: x, y (altura do chão), z.
import json, os
AQUI = os.path.dirname(os.path.abspath(__file__))
D = json.load(open(os.path.join(AQUI, "i08c_plano.json"), encoding="utf-8"))
nome = lambda p: f"Poste_RE_{p['id']:04d}" if p["rede"] == "RE" else f"PosteEnergia_LN_{p['id']:03d}"
L = []
for p in D["novos_postes"]:
    L.append(f"P|{p['rede']}|{nome(p)}|{p['x']:.3f}|{p['z']:.3f}|{p['y']:.3f}|{p['braco'][0]:.4f}|{p['braco'][1]:.4f}|{1 if p['canteiro'] else 0}|{p['linha'][0]:.4f}|{p['linha'][1]:.4f}")
for n, y in D.get("ajuste_nivel", {}).items(): L.append(f"A|{n}|{y:.3f}")
for v in D["novos_vaos"]: L.append(f"V|{v['rede']}|{v['a']}|{v['b']}")
for l in D["luz"]:
    if l["destino"] is None: continue
    L.append(f"L|{l['nome']}|{l['destino'][0]:.3f}|{(l['chao'] if l['chao'] is not None else l['y']):.3f}|{l['destino'][1]:.3f}")
open(os.path.join(AQUI, "i08c_plano_unity.txt"), "w", encoding="utf-8").write("\n".join(L) + "\n")
print(len(L), "linhas")
