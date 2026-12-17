"""Junta os fragmentos .gdpart de cada classe parcial em um .gd (ver docs/godot/GUIA_PORTE.md §0.4).
Uso: python tools/godot/juntar_parciais.py"""
import csv, os, collections
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
G = os.path.join(RAIZ, "PipaVerse-Godot")
grupos = collections.defaultdict(list)
with open(os.path.join(RAIZ, "tools", "godot", "registro_tipos.tsv"), encoding="utf-8") as f:
    for r in csv.DictReader(f, delimiter="\t"):
        if r["parcial"].startswith("parcial->"):
            grupos[r["parcial"][len("parcial->"):]].append(r["caminho_gd"])
for alvo, frags in grupos.items():
    frags = sorted(set(frags))
    principal = os.path.basename(alvo)[:-3] + ".gdpart"
    frags.sort(key=lambda p: (os.path.basename(p) != principal, p))
    partes, faltam = [], []
    for fr in frags:
        p = os.path.join(G, fr)
        if os.path.exists(p):
            partes.append("# ---- " + os.path.basename(fr) + "\n" + open(p, encoding="utf-8").read().rstrip() + "\n")
        else:
            faltam.append(fr)
    if not partes:
        continue
    if not partes[0].split("\n", 2)[1].startswith("class_name"):
        print("AVISO", alvo, ": o fragmento principal", principal, "não começa com class_name")
    destino = os.path.join(G, alvo)
    os.makedirs(os.path.dirname(destino), exist_ok=True)
    cab = partes[0].split("\n", 1)[1]
    corpo = cab + "\n" + "\n".join(partes[1:])
    open(destino, "w", encoding="utf-8").write("# GERADO por tools/godot/juntar_parciais.py — edite os .gdpart\n" + corpo)
    print(f"{alvo}: {len(partes)} fragmentos" + (f", faltam {len(faltam)}" if faltam else ""))
