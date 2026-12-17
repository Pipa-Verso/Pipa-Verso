# Texturas usadas pelos materiais do Quarto_Adulto (Comprimido) e se algum outro material/prefab/cena as usa. Só leitura.
# Uso: python texturas_adulto.py
import os, re, glob
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
pasta = os.path.join(A, r"Cenario\Prologo\Comprimido\Quarto_Adulto")
gu = set()
for m in glob.glob(os.path.join(pasta, "*.mat")):
    gu |= set(re.findall(r"m_Texture: \{fileID: 2800000, guid: ([0-9a-f]{32})", open(m, encoding="utf-8").read()))
print("texturas usadas pelo Quarto_Adulto:", len(gu))
# arquivo de cada guid (só TexturasGlb e Texturas)
arq = {}
for d in ("TexturasGlb", "Texturas"):
    for mp in glob.glob(os.path.join(A, d, "**", "*.meta"), recursive=True):
        with open(mp, encoding="utf-8", errors="ignore") as f:
            f.readline(); l = f.readline()
        if l.startswith("guid:") and l.split()[1] in gu: arq[l.split()[1]] = mp[:-5]
outros = {g: [] for g in gu}
for ext in ("*.mat", "*.prefab", "*.asset"):
    for p in glob.glob(os.path.join(A, "**", ext), recursive=True):
        if p.startswith(pasta) or os.path.getsize(p) > 3_000_000: continue
        t = open(p, encoding="utf-8", errors="ignore").read()
        for g in gu:
            if g in t: outros[g].append(p)
tot = 0; so = []
for g in sorted(gu):
    f = arq.get(g, "?"); tam = os.path.getsize(f) if os.path.exists(f) else 0
    if not outros[g]: so.append(f); tot += tam
    print(("SÓ ADULTO " if not outros[g] else "COMPARTILHADA ") + f"{tam/1e6:6.2f} MB {f}" + ("" if not outros[g] else f"  <- {outros[g][:2]}"))
print(f"apagáveis: {len(so)} arquivos, {tot/1e6:.1f} MB")
