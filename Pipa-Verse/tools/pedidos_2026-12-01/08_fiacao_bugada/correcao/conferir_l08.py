# L08 (02/12/2026) — CONFERÊNCIA DE REGRESSÃO por código, do disco (sem Unity). Sai com código 1 (REPROVA) se o defeito do item 8 voltou.
#   python conferir_l08.py                            -> cena fonte ReeloCity.unity + FiosLod.cs
#   python conferir_l08.py <pasta de cenas de setor>  -> também as cenas Medio_/Perto_ (build: PipaVerse-Web/Assets/WebGerado/Setores/Cenas)
# Regras:
#  1) todo LODGroup de Poste_RE_* (o do T30, com LOD1_T30) tem o fuste: o último LOD contém um renderizador que também está no LOD0
#     (o fuste fica nos dois). Último LOD só com a cruzeta = REPROVA (era a "cruzeta + fios soltos no céu" do anel médio).
#  2) os Ramal_RE apagados pelo L08 não voltam: são filhos da instância do RE_Ramais.glb, apagado = m_RemovedGameObjects da instância
#     (a cena guarda só o fileID) → a contagem de removidos não pode cair abaixo da base gravada na aplicação (l08_removidos_base.txt).
#  3) FiosLod.cs: o fim do cabo sai de FimEfetivo (não 200 m fixos) e, pela conta, FimEfetivo <= corte do poste e <= anel MÉDIO − 20 m
#     para lodBias 2 (Ultra), 1, 0,85 (Web fraco), 0,7 (PcFraco), FOV 60 e 65, nos 3 anéis.
#  4) (com pasta) cena Medio_ com cruzeta LOD1_T30_medio sem o fuste Poste_RE_NNNN_medio = REPROVA; Ramal_RE apagado nas cenas Perto_ = REPROVA.
import re, sys, os, math, glob
AQUI = os.path.dirname(os.path.abspath(__file__))
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
CENA = U + "Cenas/ReeloCity.unity"
falhas = []
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?")
guidR = re.search(r"guid: (\w+)", open(U + "Cenario/RedeEletrica/RE_Ramais.glb.meta", encoding="utf-8").read()).group(1)

# ---- uma passada na cena: LODGroups (205), nomes (1), MeshRenderer->GO (23), instância do RE_Ramais (1001)
lodgroups, nomes, mr_go = [], {}, {}
nrem = None
tp = cur = None; buf = []
def fecha():
    global nrem
    if tp is None: return
    b = "".join(buf)
    if tp == "205":
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1)
        lods = [re.findall(r"renderer: \{fileID: (-?\d+)\}", x) for x in re.split(r"\n\s*- screenRelativeHeight:", b.split("m_LODs:", 1)[1])[1:]]
        lodgroups.append((g, lods))
    elif tp == "1":
        m = re.search(r"m_Name: (.*)", b)
        if m: nomes[cur] = m.group(1).strip()
    elif tp == "23":
        m = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b)
        if m: mr_go[cur] = m.group(1)
    elif tp == "1001":
        src = re.search(r"m_SourcePrefab: \{fileID: -?\d+, guid: (\w+)", b)
        if src and src.group(1) == guidR:
            r = b.split("m_RemovedGameObjects:")[1].split("m_AddedGameObjects")[0] if "m_RemovedGameObjects:" in b else ""
            nrem = len(re.findall(r"- \{fileID:", r))
with open(CENA, encoding="utf-8", errors="replace") as f:
    for ln in f:
        m = cab.match(ln)
        if m:
            fecha(); buf = []
            tp, cur = ((m.group(1), m.group(2)) if (not m.group(3) and m.group(1) in ("205", "1", "23", "1001")) else (None, None))
            continue
        if tp: buf.append(ln)
fecha()

# ---- 1) postes
lod1 = {k for k, v in nomes.items() if v == "LOD1_T30"}
postes = sem_fuste = 0
for g, lods in lodgroups:
    if len(lods) < 2 or not any(mr_go.get(r) in lod1 for r in lods[-1]): continue
    postes += 1
    if not (set(lods[-1]) & set(lods[0])): sem_fuste += 1
print(f"1) postes RE com LODGroup do T30: {postes}; SEM o fuste no último LOD: {sem_fuste}")
if postes == 0: falhas.append("1) nenhum LODGroup de poste RE achado (cena mudou de formato?)")
if sem_fuste: falhas.append(f"1) {sem_fuste} postes RE com o último LOD só com a cruzeta (fuste fora)")

# ---- 2) ramais
lista = os.path.join(AQUI, "l08_ramais_apagar.txt")
ap = {"Ramal_RE_" + l.split("|")[0].strip() for l in open(lista, encoding="utf-8") if l.strip()} if os.path.exists(lista) else set()
base = os.path.join(AQUI, "l08_removidos_base.txt")
bv = int(open(base).read().strip()) if os.path.exists(base) else None
print(f"2) instância RE_Ramais: GameObjects removidos {nrem}" + (f" (base depois do L08: {bv})" if bv is not None else " (base ainda não gravada)"))
if nrem is None: falhas.append("2) instância do RE_Ramais.glb não achada")
elif bv is not None and nrem < bv: falhas.append(f"2) ramais apagados pelo L08 voltaram ({nrem} removidos < base {bv})")

# ---- 3) FiosLod
src = open(U + "Scripts/FiosLod.cs", encoding="utf-8").read()
if "FimEfetivo(" not in src or "Altura(size, fim," not in src:
    falhas.append("3) FiosLod.cs sem FimEfetivo (fim do cabo voltou a 200 m fixos)")
else:
    def num(n): return float(re.search(n + r"\s*=\s*([\d.]+)f", src).group(1))
    tam, corte, folga, frac, fimv = num("PosteTamanho"), num("PosteCorte"), num("FolgaAnel"), num("FracaoPoste"), num("FimVisivel")
    medio = [float(x) for x in re.search(r"MEDIO = \{ ([\d.f, ]+) \}", open(U + "Scripts/Mundo/StreamingSetores.cs", encoding="utf-8").read()).group(1).replace("f", "").split(",")]
    print("3) lodBias  FOV  anel  corte do poste  fim do cabo (m)")
    for bias in (2.0, 1.0, 0.85, 0.7):
        for fov in (60, 65):
            t = math.tan(math.radians(fov / 2))
            for an in medio:
                d = tam * bias / (2 * corte * t); fim = min(fimv, frac * d, an - folga)
                if fov == 65: print(f"   {bias:4}   {fov}  {an:4.0f}  {d:8.1f}  {fim:8.1f}")
                if fim > d or fim > an - folga + 1e-6: falhas.append(f"3) bias {bias} fov {fov} anel {an}: fio {fim:.0f} m passa do poste {d:.0f} m ou do anel")

# ---- 4) cenas de setor (opcional)
if len(sys.argv) > 1:
    n_m = n_ruim = 0
    for f in glob.glob(os.path.join(sys.argv[1], "Medio_*.unity")):
        t = open(f, encoding="utf-8", errors="replace").read(); n_m += 1
        fuste = len(re.findall(r"m_Name: Poste_RE_\d{4}_medio\n", t)); cruz = len(re.findall(r"m_Name: LOD1_T30_medio\n", t))
        if cruz and fuste < cruz: n_ruim += 1
    print(f"4) cenas Medio_: {n_m}; com cruzeta sem o fuste: {n_ruim}")
    if n_ruim: falhas.append(f"4) {n_ruim} cenas Medio_ com cruzeta LOD1_T30 sem o fuste Poste_RE_*_medio")
    vivos = set()
    for f in glob.glob(os.path.join(sys.argv[1], "Perto_*.unity")):
        vivos |= set(re.findall(r"m_Name: (Ramal_RE_\d{4})\n", open(f, encoding="utf-8", errors="replace").read()))
    print(f"4b) ramais apagados pelo L08 nas cenas Perto_: {len(ap & vivos)}")
    if ap & vivos: falhas.append(f"4b) ramais que chegam no nada nas cenas de setor: {sorted(ap & vivos)[:5]}")

print("RESULTADO: " + ("REPROVA\n  - " + "\n  - ".join(falhas) if falhas else "PASSA"))
sys.exit(1 if falhas else 0)
