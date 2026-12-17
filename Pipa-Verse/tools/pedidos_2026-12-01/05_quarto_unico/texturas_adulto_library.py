# Item 05 (02/12/2026): texturas de TexturasGlb citadas pelos materiais do quarto do adulto, lidas dos ARTEFATOS de importação
# que ficaram no Library (cada artefato guarda o caminho do material e os guids das texturas como texto). Só lê.
# Uso: python texturas_adulto_library.py <tg.txt: "guid caminho" de TexturasGlb> <orfas.txt> <saida.txt>
import os, re, sys
LIB = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Library\Artifacts"
tg = {l.split()[0]: l.split(None, 1)[1].strip() for l in open(sys.argv[1], encoding="utf-8") if l.strip()}
orf = {l.split()[0] for l in open(sys.argv[2], encoding="utf-8") if re.match(r"^[0-9a-f]{32} ", l)}
mats, usadas = set(), {}
for raiz, _, arqs in os.walk(LIB):
    for a in arqs:
        p = os.path.join(raiz, a)
        try:
            if os.path.getsize(p) > 256 * 1024: continue
            d = open(p, "rb").read()
        except OSError: continue
        m = re.search(rb"Assets/PipaVerse/Cenario/Prologo/Comprimido/Quarto_Adulto/([^/\x00]+?)\.mat", d)
        if not m: continue
        nome = m.group(1).decode("latin1"); mats.add(nome)
        for g in set(re.findall(rb"[0-9a-f]{32}", d)):
            g = g.decode()
            if g in tg: usadas.setdefault(g, set()).add(nome)
with open(sys.argv[3], "w", encoding="utf-8") as f:
    f.write(f"# {len(mats)} materiais do adulto achados no Library; {len(usadas)} texturas de TexturasGlb citadas por eles\n")
    for g, ns in sorted(usadas.items(), key=lambda x: (x[0] not in orf, x[0])):
        f.write(f"{'SO_ADULTO' if g in orf else 'COMPARTILHADA'} {g} {os.path.getsize(tg[g]) if os.path.exists(tg[g]) else 0} {tg[g]} <- {','.join(sorted(ns))}\n")
print(len(mats), "materiais;", len(usadas), "texturas;", sum(1 for g in usadas if g in orf), "só do adulto (órfãs)")
