# Item 8 (01/12/2026) — SÓ LEITURA. Lê as cenas de setor da BUILD b20 (PipaVerse-Web/Assets/WebGerado/Setores/Cenas, geradas
# 01/12 12:11-12:26 da ReeloCity de hoje) e mede, para postes e cabos, o tamanho do LODGroup e o último corte (screenRelativeHeight).
# Distância em que some (como a Unity faz): d = size * lodBias / (2 * h * tan(fov/2)).
# Para cabos, o FiosLod.cs troca o corte para FimVisivel = 200 m (em metros, já descontando lodBias e fov na hora de processar).
import re, glob, os, math, collections, sys

SC = r"D:/Pipa Verse/PipaVerse-Web/Assets/WebGerado/Setores/Cenas"
if len(sys.argv) > 1: SC = sys.argv[1]
FOVS = (65.0,)
BIAS = (2.0, 0.85, 0.7)

def tipo(n):
    if re.match(r"Poste_RE_\d+$", n): return "poste RE"
    if re.match(r"PosteEnergia_LN_\d+$", n): return "poste LN antiga"
    if re.match(r"Poste_\d+(\.\d+)?$", n) or re.match(r"Poste_\d+_Liso", n): return "poste Vila/luz (Poste_NN)"
    if re.match(r"Fios_RE_", n): return "cabo RE (vão)"
    if re.match(r"Ramal_RE_", n): return "ramal RE"
    if re.match(r"Fios_LN_", n): return "cabo LN antiga"
    if re.match(r"Fios_\d\d_\d\d", n): return "cabo Vila"
    if re.match(r"Ramal_Casa_", n): return "ramal Vila"
    if n.startswith("LOD1_T30"): return "LOD1 do poste RE (cópia)"
    return None

res = collections.defaultdict(list)   # (cena_tipo, tipo) -> [(size, h_ult, nome)]
for f in sorted(glob.glob(os.path.join(SC, "*.unity"))):
    kind = os.path.basename(f).split("_")[0]
    t = open(f, encoding="utf-8", errors="replace").read()
    docs = t.split("\n--- ")
    names = {}
    lgs = []
    for d in docs:
        m = re.match(r"!u!(\d+) &(-?\d+)", d)
        if not m: continue
        c, i = m.group(1), m.group(2)
        if c == "1":
            mm = re.search(r"m_Name: (.*)", d)
            if mm: names[i] = mm.group(1).strip()
        elif c == "205":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)", d).group(1)
            s = float(re.search(r"m_Size: ([-\d.eE]+)", d).group(1))
            hs = [float(x) for x in re.findall(r"screenRelativeHeight: ([-\d.eE]+)", d)]
            lgs.append((g, s, hs))
    for g, s, hs in lgs:
        n = names.get(g, "")
        base = n[:-6] if n.endswith("_medio") else n
        ty = tipo(base)
        if ty and hs: res[(kind, ty)].append((s, hs[-1], n))
    del t, docs

def dist(s, h, bias, fov):
    return s * bias / (2 * h * math.tan(math.radians(fov / 2)))

print("LOD de postes e cabos nas cenas de setor:", SC)
print("d = size*lodBias/(2*h*tan(fov/2)); FOV 65 (câmera da ReeloCity); lodBias 2 (Ultra) / 0,85 (PcFraco Web) / 0,7 (PcFraco Windows)")
for (kind, ty), L in sorted(res.items()):
    sizes = sorted(x[0] for x in L); hs = collections.Counter(round(x[1], 4) for x in L)
    s_min, s_med, s_max = sizes[0], sizes[len(sizes)//2], sizes[-1]
    hmed = sorted(x[1] for x in L)[len(L)//2]
    linha = f"{kind:6s} {ty:28s} n={len(L):5d} size min/med/max {s_min:6.2f}/{s_med:6.2f}/{s_max:6.2f}  corte h={dict(hs.most_common(3))}"
    for b in BIAS:
        linha += f" | bias {b}: some a {dist(s_min, hmed, b, 65):5.0f}-{dist(s_max, hmed, b, 65):5.0f} m (med {dist(s_med, hmed, b, 65):5.0f})"
    print(linha)
print("Cabos com FiosLod: some a 200 m (FimVisivel), em qualquer lodBias/FOV (o FiosLod multiplica o limiar pelo lodBias da hora).")
