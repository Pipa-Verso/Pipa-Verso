# T12 (26/11/2026): do t12_plano.json para a lista que o t12_aplicar.cs lê (t12_plano_unity.txt), com os ramais que ENTRAM:
# cada ramal que sai (cruza a rua / nível diferente) é religado ao poste mais perto que obedece a regra nova (t12_regra.motivo_ramal),
# a ≤ 30 m (RAMAL_MAX do rede_nova.py), sem passar por outro prédio e com o poste ainda ligado à rede. Sem poste assim: só sai.
# Pontas: no poste = ponto "bt" do gerador (gerar_rede_blender.py:241-246), deslocamento em relação à BASE do poste (o C# soma à posição
# ATUAL do Poste_RE_xxxx na cena, que o P05 pode ter movido); na parede = a mesma ponta do ramal de hoje (RE_Ramais.glb, roldana).
# Eixos: Unity = (X, Z, Y) do Blender (RE_Postes.glb: Poste_RE_0000 glTF (-165, 0,15, -65) = Unity (-165, 0,15, 65) = Blender (-165, 65, 0,15)).
import json, math, sys, numpy as np
from shapely.geometry import Polygon, LineString, Point
from shapely.strtree import STRtree
from t12_regra import motivo_ramal, terreno
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios")
from glb import Glb
C = r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/"
R = json.load(open(C + "rede_nova.json", encoding="utf-8")); Q = json.load(open(C + "quadros_postes.json"))
PL = json.load(open("t12_plano.json", encoding="utf-8"))
TOPO, Z_BT = 9.3, 7.3
def larg(z): return 0.16 + (0.07 - 0.16) * max(0.0, z) / TOPO
def off_bt(i):
    X = np.array(Q[i]["x"]); o = -X * (larg(Z_BT) + 0.07) + np.array([0, 0, Z_BT + 0.1]); return np.array([o[0], o[2], o[1]])   # Unity
B = [np.array(q["p"]) for q in Q]
g = Glb(r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/RE_Ramais.glb")
vert = {}
for n in g.J["nodes"]:
    if "mesh" in n and n["name"].startswith("Ramal_RE_"):
        P = np.vstack([p for _, p in g.prims(n["mesh"])]); vert[n["name"]] = np.c_[P[:, 0], P[:, 1], -P[:, 2]]   # Unity
# conferência do eixo/deslocamento: ponta do ramal de hoje no poste × base + off_bt (postes que o P05 não moveu)
err = []
for i, r in enumerate(R["ramais"][:80]):
    V = vert.get(f"Ramal_RE_{i:04d}")
    if V is None: continue
    b = B[r["de"]]; pu = np.array([b[0], b[2], b[1]]) + off_bt(r["de"])
    err.append(np.linalg.norm(V - pu, axis=1).min())
print("ponta no poste: gerador × RE_Ramais.glb, mediana %.3f m, máx %.3f m (80 ramais)" % (np.median(err), max(err)))
PRED = [Polygon(p[0]) for p in R["predios"]]; TP = STRtree(PRED)
fora = {(v["a"], v["b"]) for v in PL["vaos_saem"]}
grau = {}
for a, b, *_ in R["vaos"]:
    if (a, b) in fora: continue
    grau[a] = grau.get(a, 0) + 1; grau[b] = grau.get(b, 0) + 1
XY = np.array([[b[0], b[1]] for b in B])
lin, entram, so_sai = [], [], []
for v in PL["vaos_saem"]: lin.append(f"V|{v['a']:04d}|{v['b']:04d}|{v['motivo']}")
for r in PL["ramais_saem"]:
    i = int(r["nome"][-4:]); x, y = r["ate"]; V = vert.get(r["nome"])
    lin.append(f"R|{i:04d}|{r['motivo']}")
    if V is None: so_sai.append(r["nome"]); continue
    perto_fim = V[np.hypot(V[:, 0] - x, V[:, 2] - y) < 0.35]
    fim = perto_fim.mean(0) if len(perto_fim) else V[np.argmax(np.hypot(V[:, 0] - B[r["de"]][0], V[:, 2] - B[r["de"]][1]))]
    zc = fim[1] - 3.2
    alvo = Point(x, y); dono = [PRED[int(k)] for k in TP.query(alvo.buffer(0.6)) if PRED[int(k)].distance(alvo) < 0.6]
    d = np.hypot(XY[:, 0] - x, XY[:, 1] - y); melhor = None
    for trav in (False, True):                       # 1º poste do MESMO lado; sem ele, travessia em ângulo reto
        for j in np.argsort(d)[:40]:
            if d[j] > 30: break
            if j == r["de"] or grau.get(int(j), 0) == 0: continue
            if motivo_ramal(tuple(B[j]), (x, y, zc), travessia_ok=trav) is not None: continue
            s = LineString([(B[j][0], B[j][1]), (x, y)])
            corpo = LineString([s.interpolate(0.0), s.interpolate(max(0.0, s.length - 0.6))])
            if any(PRED[int(k)].intersects(corpo) for k in TP.query(corpo)): continue
            melhor = int(j); break
        if melhor is not None: break
    if melhor is None: so_sai.append(r["nome"]); continue
    o = off_bt(melhor); grande = R["ramais"][i]["grande"]
    lin.append(f"N|{i:04d}|Poste_RE_{melhor:04d}|{o[0]:.4f},{o[1]:.4f},{o[2]:.4f}|{fim[0]:.4f},{fim[1]:.4f},{fim[2]:.4f}|{1 if grande else 0}")
    entram.append((r["nome"], melhor, round(float(d[melhor]), 1)))
open("t12_plano_unity.txt", "w", encoding="utf-8", newline="\n").write("\n".join(lin) + "\n")
json.dump({"ramais_entram": entram, "ramais_so_saem": so_sai}, open("t12_ramais.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("vãos saem", len(PL["vaos_saem"]), "| ramais saem", len(PL["ramais_saem"]), "| ramais religados (entram)", len(entram), "| ramais sem poste certo (só saem)", len(so_sai))
