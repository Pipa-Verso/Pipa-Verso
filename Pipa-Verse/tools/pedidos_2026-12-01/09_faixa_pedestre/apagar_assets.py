# Item 9 — apaga (Unity fechado) cada asset de lista_apagar.txt e o .meta dele. Recusa caminho fora de PisosCelula/Recortes.
import os
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
ok = falta = 0; log = []
for l in open(os.path.join(AQUI, "lista_apagar.txt"), encoding="utf-8"):
    l = l.strip()
    if not l: continue
    assert l.startswith("Assets/PipaVerse/Gerado/PisosCelula/") or l.startswith("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_"), l
    p = os.path.join(RAIZ, l.replace("/", os.sep))
    for q in (p, p + ".meta"):
        if os.path.exists(q): os.remove(q); ok += 1; log.append(l if q == p else l + ".meta")
        else: falta += 1
open(os.path.join(AQUI, "apagados.txt"), "w", encoding="utf-8").write("\n".join(log) + "\n")
print("apagados %d arquivos (assets + .meta), não achados %d" % (ok, falta))
