# L08 (02/12/2026) — decide FORA do Unity, pela MALHA lida do disco, quais Ramal_RE chegam no nada (ANALISE 6.3; decisão do coordenador:
# "ramal sem casa/prédio pela malha = APAGAR"). Nada é gravado fora desta pasta.
# Ponta do ramal na parede: vértices do nó Ramal_RE_NNNN do RE_Ramais.glb (no mundo pela instância da cena) -> a ponta mais longe do poste.
# Malhas de hoje (ReeloCity.unity do disco, cena02.pkl relido agora): cada renderizador ATIVO vira a caixa da SUA malha no mundo:
#   .asset -> m_LocalAABB da malha; .glb/.gltf ligado por MeshFilter -> nó do glb com o mesmo nome do GameObject (min/max do POSITION);
#   instância de .glb -> cada nó com malha do glb (transformação do nó x instância).
# A ponta "tem casa/prédio" se estiver a <= 0,3 m da caixa de alguma malha que não seja rede elétrica, rua/chão, vegetação ou poste.
# Saída: l08_ramais_apagar.txt (NNNN|motivo), ramais_malha.txt (relatório), ramais_malha.json.
import sys, os, re, json, struct, pickle, math, collections, glob
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import base08 as B
B.go2tr = {v[0]: k for k, v in B.trs.items()}
g2f = pickle.load(open(os.path.join(AQUI, "g2f.pkl"), "rb"))
FOLGA = 0.3
C = np.diag([-1.0, 1.0, 1.0, 1.0])   # glTF -> Unity (glTFast inverte x)

def glb_json(f):
    b = open(f, "rb").read()
    if f.lower().endswith(".gltf"): return json.loads(b), None
    n = struct.unpack_from("<I", b, 12)[0]; J = json.loads(b[20:20 + n]); o = 20 + n
    bin_ = None
    if o + 8 <= len(b):
        ln = struct.unpack_from("<I", b, o)[0]; bin_ = b[o + 8:o + 8 + ln]
    return J, bin_
def nmat(nd):
    if "matrix" in nd: return np.array(nd["matrix"]).reshape(4, 4).T
    T = np.eye(4); T[:3, 3] = nd.get("translation", [0, 0, 0]); x, y, z, w = nd.get("rotation", [0, 0, 0, 1])
    R = B.q2m(x, y, z, w); M = np.eye(4); M[:3, :3] = R @ np.diag(nd.get("scale", [1, 1, 1])); return T @ M
def mesh_caixa(J, mi):
    lo, hi = np.full(3, 1e9), np.full(3, -1e9)
    for pr in J["meshes"][mi]["primitives"]:
        a = J["accessors"][pr["attributes"]["POSITION"]]
        if "min" in a: lo = np.minimum(lo, a["min"]); hi = np.maximum(hi, a["max"])
    return (lo, hi) if lo[0] < 1e8 else None
def cantos(lo, hi):
    return np.array([[x, y, z, 1] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])])
def caixa_mundo(W, lo, hi):
    P = (W @ cantos(lo, hi).T).T[:, :3]; return P.min(0), P.max(0)

# ---------------- 1) caixas das malhas de hoje
EXC_CAM = re.compile(r"(Palmeira|Jacaranda|Coqueiro|Ipe_|Mangueira|RedeEletrica|MalhaViaria|Vila_Fiacao|Floresta|Vegeta|Arvore|arvore|Tree|Mata|Grama|grama|Chao|chao|Terreno|Ruas?_|Calcada|calcada|Agua|Fundo_lago|Poste|poste|Fios|Ramal|Placa|Semaforo|Sinaliz|Faixa|Meio_?fio|Guia)")
caixas = []   # (lo, hi, nome, caminho)
jcache = {}
def J_de(f):
    if f not in jcache:
        try: jcache[f] = glb_json(f)
        except Exception as e: jcache[f] = (None, None)
    return jcache[f]
asset_aabb = {}
def asset_caixas(arq):
    if arq in asset_aabb: return asset_aabb[arq]
    d = {}; cur = None; buf = []
    cab = re.compile(r"^--- !u!(\d+) &(-?\d+)")
    def fecha():
        if cur is None: return
        t = "".join(buf); k = t.rfind("m_LocalAABB:")
        if k < 0: return
        c = re.search(r"m_Center: \{x: ([-\d.eE+]+), y: ([-\d.eE+]+), z: ([-\d.eE+]+)\}", t[k:]); e = re.search(r"m_Extent: \{x: ([-\d.eE+]+), y: ([-\d.eE+]+), z: ([-\d.eE+]+)\}", t[k:])
        if c and e:
            c = np.array([float(v) for v in c.groups()]); e = np.array([float(v) for v in e.groups()]); d[cur] = (c - e, c + e)
    with open(arq, encoding="utf-8", errors="replace") as f:
        for ln in f:
            m = cab.match(ln)
            if m:
                fecha(); cur = m.group(2) if m.group(1) == "43" else None; buf = []
            elif cur is not None:
                if "_typelessdata" in ln or "m_IndexBuffer" in ln: continue   # não guarda os dados brutos
                buf.append(ln)
    fecha(); asset_aabb[arq] = d; return d

sem = collections.Counter(); semcx = []   # renderizadores sem caixa (pivô, caminho): ramal perto de um deles NÃO se apaga (dúvida)
for go, (fid, guid) in B.mf.items():
    # transform do GameObject
    ti = B.go2tr.get(go) if hasattr(B, "go2tr") else None
    if ti is None: continue
    if not B.ativo(ti): continue
    cam = B.caminho(ti)
    if EXC_CAM.search(cam): continue
    arq = g2f.get(guid)
    if not arq and re.search(r"(Engradado|Caixote|Lixeira|Banco)", cam): sem["LOD1 do prédio (LOD0 lido) / objeto solto"] += 1; continue
    if not arq: sem["sem arquivo"] += 1; semcx.append((B.mundo(ti)[:3, 3], cam)); continue
    W = B.mundo(ti); ext = os.path.splitext(arq)[1].lower(); lohi = None
    if ext == ".asset":
        lohi = asset_caixas(arq).get(fid)
        if lohi is not None: lo, hi = caixa_mundo(W, *lohi)
    elif ext in (".glb", ".gltf"):
        J, _ = J_de(arq)
        if J:
            nome = cam.split("/")[-1]
            nd = next((n for n in J["nodes"] if n.get("name") == nome and "mesh" in n), None)
            mi = nd["mesh"] if nd else next((i for i, m in enumerate(J["meshes"]) if m.get("name") == nome), None)
            if mi is None and re.search(r"_\d+$", nome):   # glTFast parte a malha de várias submalhas em filhos "<nó>_<k>": caixa da malha inteira do nó
                base = re.sub(r"_\d+$", "", nome)
                nd = next((n for n in J["nodes"] if n.get("name") == base and "mesh" in n), None)
                mi = nd["mesh"] if nd else next((i for i, m in enumerate(J["meshes"]) if m.get("name") == base), None)
            cx = mesh_caixa(J, mi) if mi is not None else None
            if cx is not None:
                lohi = cx; lo, hi = caixa_mundo(W @ C, *cx)   # vértice Unity = C · vértice glTF
    if lohi is None and (cam.endswith("/LOD1") or re.search(r"(Engradado|Caixote|Lixeira|Banco)", cam)): sem["LOD1 do prédio (LOD0 lido) / objeto solto"] += 1; continue
    if lohi is None: sem[ext or "?"] += 1; semcx.append((W[:3, 3], cam + " [" + os.path.basename(arq) + "]")); continue
    caixas.append((lo, hi, cam.split("/")[-1], cam))
n_mf = len(caixas)
# instâncias de prefab .glb/.gltf: cada nó com malha
for pid, pi in B.pis.items():
    arq = g2f.get(pi["guid"]);
    if not arq or os.path.splitext(arq)[1].lower() not in (".glb", ".gltf"): continue
    if pi["pai"] != "0" and not B.ativo(pi["pai"]): continue
    nomeI = next((v.strip() for t, pp, v in pi["mods"] if pp == "m_Name"), os.path.basename(arq))
    camI = (B.caminho(pi["pai"]) + "/" if pi["pai"] != "0" else "") + nomeI
    if EXC_CAM.search(camI): continue
    Wi = (B.mundo(pi["pai"]) if pi["pai"] != "0" else np.eye(4)) @ B.raiz_prefab(pi)
    J, _ = J_de(arq)
    if not J: continue
    def visita(i, P):
        nd = J["nodes"][i]; M = P @ nmat(nd)
        if "mesh" in nd and not EXC_CAM.search(nd.get("name", "")):
            cx = mesh_caixa(J, nd["mesh"])
            if cx is not None:
                lo, hi = caixa_mundo(Wi @ C @ M, *cx); caixas.append((lo, hi, nd.get("name", "?"), camI + "/" + nd.get("name", "?")))
        for k in nd.get("children", []): visita(k, M)
    for sc in J.get("scenes", [{"nodes": list(range(len(J["nodes"])))}]):
        for i in sc["nodes"]: visita(i, np.eye(4))
print(f"caixas de malha: {len(caixas)} (MeshFilter {n_mf}, nós de instância {len(caixas) - n_mf}); sem caixa: {dict(sem)}")
LO = np.array([c[0] for c in caixas]); HI = np.array([c[1] for c in caixas])

# ---------------- 2) pontas dos ramais (RE_Ramais.glb x instância)
RAM = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/RE_Ramais.glb"
gR = B.guid_de(RAM)
piR = [ (k, p) for k, p in B.pis.items() if p["guid"] == gR ]
assert len(piR) == 1, piR
kR, pR = piR[0]; WR = B.mundo(pR["pai"]) @ B.raiz_prefab(pR)
J, BIN = glb_json(RAM)
def pos(ai):
    a = J["accessors"][ai]; bv = J["bufferViews"][a["bufferView"]]; o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); st = bv.get("byteStride", 12)
    return np.array([struct.unpack_from("<3f", BIN, o + j * st) for j in range(a["count"])])
# postes RE no mundo (P05 setores_rede.pkl tem a posição; aqui: 02_postes_duplicados/postes.json)
PJ = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/postes.json", encoding="utf-8"))
pl = PJ if isinstance(PJ, list) else PJ.get("postes", PJ)
postes = [(p.get("nome"), p["x"], p["z"]) for p in pl if str(p.get("nome", "")).startswith("Poste_RE_")]
PX = np.array([[p[1], p[2]] for p in postes])
# ramais presentes hoje: nas cenas Perto da build b20 (feitas da ReeloCity de 01/12) — os apagados pelo T12 não estão lá
SC = r"D:/Pipa Verse/PipaVerse-Web/Assets/WebGerado/Setores/Cenas"
presentes = set()
for f in glob.glob(os.path.join(SC, "Perto_*.unity")):
    for m in re.finditer(r"m_Name: Ramal_RE_(\d{4})\n", open(f, encoding="utf-8", errors="replace").read()): presentes.add(m.group(1))
R = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/rede_nova.json", encoding="utf-8"))
res = []
rx = re.compile(r"^Ramal_RE_(\d{4})")
for i, nd in enumerate(J["nodes"]):
    m = rx.match(nd.get("name", ""))
    if not m or "mesh" not in nd: continue
    k = m.group(1)
    if k not in presentes: continue
    M = WR @ C @ nmat(nd)
    V = np.vstack([pos(pr["attributes"]["POSITION"]) for pr in J["meshes"][nd["mesh"]]["primitives"]])
    Vw = (M @ np.c_[V, np.ones(len(V))].T).T[:, :3]
    a = Vw[np.argmax(np.linalg.norm(Vw - Vw.mean(0), axis=1))]; b = Vw[np.argmax(np.linalg.norm(Vw - a, axis=1))]
    da = np.min(np.hypot(*(PX - a[[0, 2]]).T)); db = np.min(np.hypot(*(PX - b[[0, 2]]).T))
    parede, poste = (b, a) if db > da else (a, b)
    jposte = int(np.argmin(np.hypot(*(PX - poste[[0, 2]]).T)))
    dentro = np.all((LO - FOLGA <= parede) & (parede <= HI + FOLGA), axis=1)
    hits = [caixas[j] for j in np.nonzero(dentro)[0]]
    plano = R["ramais"][int(k)]["ate"] if int(k) < len(R["ramais"]) else None
    res.append(dict(k=k, parede=[round(float(v), 2) for v in parede], poste=postes[jposte][0], d_poste=round(float(min(da, db)), 2),
                    plano=plano, d_plano=round(math.hypot(parede[0] - plano[0], parede[2] - plano[1]), 2) if plano else None,
                    hits=sorted({h[3] for h in hits})[:4], nhits=len(hits)))
SX = np.array([c[0] for c in semcx]) if semcx else np.zeros((0, 3))
for r in res:
    if r["nhits"] or not len(SX): continue
    d = np.hypot(SX[:, 0] - r["parede"][0], SX[:, 2] - r["parede"][2]); j = np.nonzero(d < 15.0)[0]
    r["duvida"] = [f"{semcx[i][1]} a {d[i]:.1f} m" for i in j[np.argsort(d[j])][:3]]
apagar = [r for r in res if r["nhits"] == 0 and not r.get("duvida")]
duvida = [r for r in res if r["nhits"] == 0 and r.get("duvida")]
with open(os.path.join(AQUI, "l08_ramais_apagar.txt"), "w", encoding="utf-8") as f:
    for r in apagar: f.write(f"{r['k']}|ponta na parede ({r['parede'][0]}; {r['parede'][1]}; {r['parede'][2]}) sem malha de casa/prédio a <= {FOLGA} m|poste {r['poste']}\n")
json.dump(res, open(os.path.join(AQUI, "ramais_malha.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
dp = [r["d_plano"] for r in res if r["d_plano"] is not None]
with open(os.path.join(AQUI, "ramais_malha.txt"), "w", encoding="utf-8") as f:
    f.write(f"ramais RE presentes hoje: {len(res)}; com malha de casa/prédio na ponta: {len(res) - len(apagar)}; SEM malha: {len(apagar) + len(duvida)} -> APAGAR {len(apagar)}, dúvida {len(duvida)}\n")
    f.write(f"conferência da ponta x plano de 19/10 (rede_nova.json 'ate'): mediana {np.median(dp):.2f} m, máx {max(dp):.2f} m; ponta do poste a {np.median([r['d_poste'] for r in res]):.2f} m (mediana) do Poste_RE\n")
    f.write(f"caixas de malha usadas: {len(caixas)}; sem caixa: {dict(sem)}\n\nAPAGAR:\n")
    for r in apagar: f.write(f"  Ramal_RE_{r['k']}  parede {r['parede']}  poste {r['poste']}\n")
    f.write(f"\nFICAM POR DÚVIDA (renderizador sem caixa lida a < 15 m da ponta): {len(duvida)}\n")
    for r in duvida: f.write(f"  Ramal_RE_{r['k']}  parede {r['parede']}  perto de: {'; '.join(r['duvida'])}\n")
    f.write("\nFICAM (1ª malha achada):\n")
    for r in res:
        if r["nhits"]: f.write(f"  Ramal_RE_{r['k']}  -> {r['hits'][0]}  ({r['nhits']} caixas)\n")
print(open(os.path.join(AQUI, "ramais_malha.txt"), encoding="utf-8").read()[:1500])
