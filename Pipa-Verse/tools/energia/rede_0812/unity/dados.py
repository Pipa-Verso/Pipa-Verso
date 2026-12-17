# [09/12/2026] Rede elétrica 3D APROVADA (Rede_Eletrica_3D_2026-12-08.blend, commit 1da82de16) -> dados para o Unity.
# Entrada: rede_aprovada_0812.obj (Postes.001 exportado pela interface do Blender; Forward -Z, Up Y => Unity x = vx, y = vy, z = -vz).
# Saída: rede_unity.json (postes: pé/topo; fios: pontos da catenária a cada ~1 m) e obstaculos_pipa.bytes (formato PVOB1 do
# ObstaculosPipa.cs: postes + cabos para a pipa e a linha enroscarem).
import json, math, struct, os, sys
AQUI = os.path.dirname(os.path.abspath(__file__))
OBJ = os.path.join(AQUI, "rede_aprovada_0812.obj")
FLECHA = 0.005      # barriga = 0,5 % do vão (cabo esticado; a folga medida sobre telhado é >= 1,52 m)
ACIMA = 0.4         # o poste passa 0,4 m acima do ponto do fio
RAIO_POSTE = 0.15   # raio do poste para a pipa (ObstaculosPipa)

V = []; E = []
for ln in open(OBJ, encoding="utf-8"):
    s = ln.split()
    if not s: continue
    if s[0] == "v": V.append((float(s[1]), float(s[2]), -float(s[3])))
    elif s[0] == "l": E.append((int(s[1]) - 1, int(s[2]) - 1))
# 09/12: pés medidos na cena do Unity (re0812_ajustar.cs -> pes_unity.json): pé na superfície real (Laje Nova ~12 m, platô 13 m),
# fora de banco/pista de skate; a altura fio-pé do projeto aprovado é mantida.
PES = {}
if os.path.exists(os.path.join(AQUI, "pes_unity.json")) and "--sem-pes" not in sys.argv:
    PES = {d["i"]: d for d in json.load(open(os.path.join(AQUI, "pes_unity.json")))}
AJ = json.load(open(os.path.join(AQUI, "ajustes_unity.json"))) if os.path.exists(os.path.join(AQUI, "ajustes_unity.json")) else {}
postes, fios, topo_de = [], [], {}
for a, b in E:
    pa, pb = V[a], V[b]
    if abs(pa[0] - pb[0]) < 1e-3 and abs(pa[2] - pb[2]) < 1e-3:
        lo, hi = (pa, pb) if pa[1] < pb[1] else (pb, pa)
        i = len(postes); h = hi[1] - lo[1]; d = PES.get(i)
        x, z, pe = (d["x"], d["z"], d["pe"]) if d else (lo[0], lo[2], lo[1])
        aj = AJ.get(str(i), {}); h = aj.get("h", h); x += aj.get("dx", 0.0); z += aj.get("dz", 0.0)
        postes.append({"x": round(x, 3), "z": round(z, 3), "pe": round(pe, 3), "fio": round(pe + h, 3), "topo": round(pe + h + ACIMA, 3)})
        topo_de[(round(hi[0], 2), round(hi[2], 2))] = (x, pe + h, z)
for a, b in E:
    pa, pb = V[a], V[b]
    if abs(pa[0] - pb[0]) < 1e-3 and abs(pa[2] - pb[2]) < 1e-3: continue
    pa = topo_de.get((round(pa[0], 2), round(pa[2], 2)), pa); pb = topo_de.get((round(pb[0], 2), round(pb[2], 2)), pb)
    L = math.dist(pa, pb); n = max(2, int(math.ceil(L / 1.0)))
    f = FLECHA * L; pts = []
    for k in range(n + 1):
        t = k / n
        pts.append([round(pa[i] + (pb[i] - pa[i]) * t - (4 * f * t * (1 - t) if i == 1 else 0), 3) for i in range(3)])
    fios.append({"vao": round(L, 2), "flecha": round(f, 3), "pts": pts})
json.dump({"postes": postes, "fios": fios}, open(os.path.join(AQUI, "rede_unity.json"), "w"), indent=0)
with open(os.path.join(AQUI, "obstaculos_pipa.bytes"), "wb") as w:
    w.write(b"PVOB1"); w.write(struct.pack("<i", len(postes)))
    for p in postes: w.write(struct.pack("<5f", p["x"], p["z"], p["pe"], p["topo"], RAIO_POSTE))
    w.write(struct.pack("<i", len(fios)))
    for f in fios:
        w.write(struct.pack("<i", len(f["pts"])))
        for q in f["pts"]: w.write(struct.pack("<3f", *q))
print("postes", len(postes), "fios", len(fios), "maior vão", max(f["vao"] for f in fios), "maior flecha", max(f["flecha"] for f in fios))
print("altura do fio min/max", min(p["fio"] - p["pe"] for p in postes), max(p["fio"] - p["pe"] for p in postes))
