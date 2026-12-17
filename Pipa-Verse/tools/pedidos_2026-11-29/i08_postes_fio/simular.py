# I08: conta fora do Unity. (1) a fórmula do gerador (gerar_rede_blender.py ponto/catenaria) bate com os cabos BT que JÁ estão no
# RE_Fiacao.glb? (2) os 46 vãos novos: comprimento, flecha, menor altura do telecom, folga do cabo para o asfalto (regra do T12).
import json, struct, math, sys, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios")
from t12_regra import motivo_vao
C = r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/"; RE = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/"
Q = json.load(open(C + "quadros_postes.json")); R = json.load(open(C + "rede_nova.json", encoding="utf-8"))
TOPO, Z_BT, Z_TEL1, Z_TEL2 = 9.3, 7.3, 6.2, 5.9
larg = lambda z: 0.16 + (0.07 - 0.16) * max(0, z) / TOPO
def fix(i, z, dz):
    p, X = np.array(Q[i]["p"]), np.array(Q[i]["x"]); return p - X * (larg(z) + 0.07) + np.array([0, 0, z + dz])
b = open(RE + "RE_Fiacao.glb", "rb").read(); n = struct.unpack("<I", b[12:16])[0]; G = json.loads(b[20:20 + n]); BIN = b[20 + n + 8:]
def pos(mi):
    out = []
    for pr in G["meshes"][mi]["primitives"]:
        a = G["accessors"][pr["attributes"]["POSITION"]]; bv = G["bufferViews"][a["bufferView"]]
        o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); v = np.frombuffer(BIN[o:o + 12 * a["count"]], np.float32).reshape(-1, 3)
        out.append((G["materials"][pr["material"]]["name"], v[:, [0, 2, 1]] * [1, -1, 1]))     # glTF (x, z, -y) -> Blender
    return out
err = []
for nd in G["nodes"]:
    nm = nd.get("name", "")
    if not nm.startswith("Fios_RE_") or "mesh" not in nd or "ligacao" in nm: continue
    a, c = int(nm.split("_")[2]), int(nm.split("_")[3])
    for mat, v in pos(nd["mesh"]):
        if mat.startswith("Cabo_BT"):
            for p in (fix(a, Z_BT, 0.1), fix(c, Z_BT, 0.1)): err.append(np.min(np.linalg.norm(v - p, axis=1)))
err = np.array(err)
print(f"(1) fórmula x {len(err)} pontas BT do RE_Fiacao.glb: mediana {np.median(err):.4f} m, máx {err.max():.4f} m (raio do tubo 0,018)")
alvo = json.load(open("i08_alvo.json"))["vaos"]
print("(2) vão | L m | flecha BT m | telecom mais baixo sobre o chão m | regra T12")
for nm in alvo:
    a, c = int(nm.split("_")[2]), int(nm.split("_")[3]); A, B = np.array(Q[a]["p"]), np.array(Q[c]["p"]); L = np.linalg.norm(A - B)
    t = np.linspace(0, 1, 17); zt = (fix(a, Z_TEL2, 0)[2] * (1 - t) + fix(c, Z_TEL2, 0)[2] * t) - 4 * 0.02 * L * t * (1 - t)
    chao = A[2] * (1 - t) + B[2] * t
    m = motivo_vao(tuple(A), tuple(B), "linha", R["postes"][a]["linha"]) if R["postes"][a]["linha"] == R["postes"][c]["linha"] else "outra linha"
    print(f"  {nm} | {L:5.1f} | {0.025 * L:.2f} | {np.min(zt - chao):.2f} | {m or 'ok'}")
# (3) I08b: vãos NOVOS (candidatos.py / candidatos_ln.py): regra do T12 + prédio + altura do telecom mais baixo sobre o chão
from predios import predio_no_vao
N = json.load(open("i08b_novos.json", encoding="utf-8"))["novos"]
print("(3) RE novos | L m | telecom mais baixo sobre o chão (base mais baixa) m | regra T12 | prédio")
for v in N:
    a, c = v["a"], v["b"]; A, B = np.array(Q[a]["p"]), np.array(Q[c]["p"]); L = np.linalg.norm(A - B)
    t = np.linspace(0, 1, 17); zt = (fix(a, Z_TEL2, 0)[2] * (1 - t) + fix(c, Z_TEL2, 0)[2] * t) - 4 * 0.02 * L * t * (1 - t)
    mesma = R["postes"][a]["linha"] == R["postes"][c]["linha"]
    m = motivo_vao(tuple(A), tuple(B), "linha" if mesma else "esquina", R["postes"][a]["linha"] if mesma else None)
    print(f"  {v['nome']} | {L:5.1f} | {np.min(zt - (A[2] * (1 - t) + B[2] * t)):.2f} | {m or 'ok'} | {predio_no_vao(tuple(A), tuple(B)) or 'livre'}")
import re as _re
from base import trs, gos, caminho, mundo
pl = {}
for ti, (g, fa, M) in trs.items():
    mm = _re.search(r"Bairro_LajeNova/PosteEnergia_LN_(\d+)$", caminho(ti))
    if mm: W = mundo(ti); pl[int(mm.group(1))] = (W[0, 3], W[2, 3], W[1, 3])
print("(4) LN novos | L m | telecom mais baixo (flecha 3 %) sobre o chão m | regra T12 (esquina) | prédio")
for v in json.load(open("i08b_ln.json", encoding="utf-8"))["novos"]:
    A, B = np.array(pl[v["a"]]), np.array(pl[v["b"]]); L = np.linalg.norm(A - B); t = np.linspace(0, 1, 17)
    zt = (A[2] + 5.9) * (1 - t) + (B[2] + 5.9) * t - 4 * 0.03 * L * t * (1 - t)
    print(f"  {v['nome']} | {L:5.1f} | {np.min(zt - (A[2] * (1 - t) + B[2] * t)):.2f} | {motivo_vao(tuple(A), tuple(B), 'esquina') or 'ok'} | {predio_no_vao(tuple(A), tuple(B), 5.9, 0.03) or 'livre'}")
