"""Conta, nas cenas de setor PERTO, os objetos de rua da tabela (marca ObjetoRuaNoSetor) e quais deles deixaram o colisor
separado no núcleo ("<nome>_colisor"). Saída: tsv com nome, cena, tem _colisor no núcleo, tem colisor próprio na cena."""
import re, glob, os, sys, collections
BASE = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade"
GUID_MARCA = "03bdaf27bbc34533b2a1398e35cb7f38"
nuc = open(os.path.join(BASE, "ReeloCity.unity"), encoding="utf-8", errors="replace").read()
colisores_nucleo = collections.Counter(re.findall(r"m_Name: (.*)_colisor\n", nuc))
linhas = []
for f in sorted(glob.glob(os.path.join(BASE, "Setores", "Perto_*.unity"))):
    t = open(f, encoding="utf-8", errors="replace").read()
    if GUID_MARCA not in t: continue
    docs = re.split(r"\n--- ", t); byid = {}
    for d in docs:
        m = re.match(r"(?:--- )?!u!(\d+) &(-?\d+)", d)
        if m: byid[m.group(2)] = (m.group(1), d)
    for fid, (cls, d) in byid.items():
        if cls != "1": continue
        comps = [byid.get(c, ("?", ""))for c in re.findall(r"component: \{fileID: (-?\d+)\}", d)]
        if not any(cc == "114" and GUID_MARCA in dd for cc, dd in comps): continue
        nome = re.search(r"m_Name: (.*)", d).group(1).strip()
        proprio = sum(1 for cc, _ in comps if cc in ("64", "65", "135", "136"))
        linhas.append((nome, os.path.basename(f)[:-6], colisores_nucleo.get(nome, 0), proprio))
tipos = collections.Counter()
for n, c, k, p in linhas:
    tipo = re.sub(r"[._ ]?\d+$", "", n)
    tipos[(tipo, k > 0, p > 0)] += 1
print("objetos de rua com marca nas cenas perto:", len(linhas))
print("com _colisor no núcleo:", sum(1 for l in linhas if l[2] > 0), "| com colisor próprio:", sum(1 for l in linhas if l[3] > 0))
for (tipo, nucleo, prop), n in sorted(tipos.items(), key=lambda x: -x[1]):
    print(f"  {tipo:30s} colisor_no_nucleo={nucleo!s:5s} colisor_proprio={prop!s:5s} {n}")
with open(sys.argv[1] if len(sys.argv) > 1 else "rua_colisor.tsv", "w", encoding="utf-8") as o:
    o.write("nome\tcena\tcolisor_no_nucleo\tcolisor_proprio\n")
    for l in linhas: o.write("\t".join(map(str, l)) + "\n")
