# Item 03 (02/12) — SÓ LEITURA da cena do disco: lista os MeshRenderers ATIVOS cuja caixa (AABB da malha no mundo) cai na
# caixa x0..x1 / z0..z1 — para achar QUAL malha desenha a calçada/faixa da foto. Uso: python cena_na_caixa.py x0 x1 z0 z1
import re, sys, os, json, glob, numpy as np
CENA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
x0, x1, z0, z1 = map(float, sys.argv[1:5])
AQUI = os.path.dirname(os.path.abspath(__file__))
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-01\09_faixa_pedestre\cena_faixas.py", encoding="utf-8").read()
src = src.split("saida = []")[0].replace('CENA = sys.argv[1] if len(sys.argv) > 1 else', 'CENA =')
src = src.replace(r'mesh = re.search(r"m_Mesh: \{fileID: \d+, guid: ([0-9a-f]+)", t)', r'mesh = re.search(r"m_Mesh: \{fileID: (-?\d+), guid: ([0-9a-f]+)", t); mesh = (mesh.group(2), mesh.group(1)) if mesh else None')
src = src.replace("COMP[cur] = (tipo, g.group(1), mesh.group(1) if mesh else None,", "COMP[cur] = (tipo, g.group(1), mesh,")
g = {"__name__": "x"}; exec(src, g)
COMP, go2tr, go2mr, mundo, qrot = g["COMP"], g["go2tr"], g["go2mr"], g["mundo"], g["qrot"]
cache = os.path.join(AQUI, "guid_mapa.json")
if os.path.exists(cache): G = json.load(open(cache, encoding="utf-8"))
else:
    G = {}
    for m in glob.glob(os.path.join(ASSETS, "**", "*.asset.meta"), recursive=True):
        try: G[re.search(r"guid: ([0-9a-f]+)", open(m, encoding="utf-8").read()).group(1)] = m[:-5]
        except Exception: pass
    json.dump(G, open(cache, "w", encoding="utf-8"))
def aabb(caminho):
    with open(caminho, encoding="utf-8", errors="replace") as fh:
        for ln in fh:
            if "m_LocalAABB" in ln:
                c = next(fh); e = next(fh)
                f = lambda s: [float(v) for v in re.findall(r"[-\d.eE]+", s.split(":", 1)[1])]
                return np.array(f(c)), np.array(f(e))
    return None
saida = []
for k, c in COMP.items():
    if c[0] != "33" or not c[2]: continue
    guid, fid = c[2]; cam = G.get(guid)
    if not cam: continue
    mr = go2mr.get(c[1])
    tr = go2tr.get(c[1]); P, R, S, A, nomes = mundo(tr)
    if not A or (mr and not mr[3]) or mr is None: continue
    bb = aabb(cam)
    if bb is None: continue
    cc, ee = bb; cs = [P + qrot(R, S * (cc + ee * np.array(s))) for s in np.array(np.meshgrid([-1, 1], [-1, 1], [-1, 1])).T.reshape(-1, 3)]
    cs = np.array(cs)
    if cs[:, 0].max() < x0 or cs[:, 0].min() > x1 or cs[:, 2].max() < z0 or cs[:, 2].min() > z1: continue
    saida.append({"caminho": "/".join(nomes), "malha": os.path.relpath(cam, ASSETS), "pos": [round(float(v), 3) for v in P],
                  "rot": [round(float(v), 5) for v in R], "esc": [round(float(v), 4) for v in S],
                  "caixa": [round(float(cs[:, 0].min()), 1), round(float(cs[:, 0].max()), 1), round(float(cs[:, 2].min()), 1), round(float(cs[:, 2].max()), 1)]})
for s in saida: print(s["caminho"], "|", s["malha"], s["caixa"])
json.dump(saida, open(os.path.join(AQUI, "cena_na_caixa.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
