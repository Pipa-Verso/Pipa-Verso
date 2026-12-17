"""Divide os scripts de runtime em lotes (~ALVO linhas) por pasta, para portar em paralelo. Gera tools/godot/lotes/<id>.txt"""
import os, collections
RAIZ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
OUT = r"D:\Pipa Verse\Pipa-Verse\tools\godot\lotes"; ALVO = 5200
os.makedirs(OUT, exist_ok=True)
por_pasta = collections.defaultdict(list)
for dp, dn, fn in os.walk(RAIZ):
    if os.sep + "Editor" in dp + os.sep: continue
    for f in sorted(fn):
        if f.endswith(".cs"):
            p = os.path.join(dp, f); rel = os.path.relpath(p, RAIZ).replace("\\", "/")
            n = sum(1 for _ in open(p, encoding="utf-8-sig", errors="replace"))
            top = rel.split("/")[0] if "/" in rel else "(raiz)"
            if top == "(raiz)":
                top = "raiz_jogo" if f.startswith("Jogo") else ("raiz_pipa" if f.startswith(("Pipa", "Rabiola", "Carretel", "Combate", "Cauda", "Vento", "Linha", "Manobra", "Simbolo", "Material", "Planador", "Rival", "Empinar", "Obstaculos", "Ajustes", "Dica", "Reu", "Pedra")) else "raiz_outros")
            if top == "GTA4": top = "GTA4_" + rel.split("/")[1]
            por_pasta[top].append((rel, n))
lotes = []
for top, arqs in sorted(por_pasta.items()):
    atual, tot, k = [], 0, 1
    for rel, n in arqs:
        if tot + n > ALVO and atual:
            lotes.append((f"{top}_{k}", atual, tot)); atual, tot, k = [], 0, k + 1
        atual.append(rel); tot += n
    if atual: lotes.append((f"{top}_{k}" if k > 1 else top, atual, tot))
# junta lotes pequenos (< 1500) com o seguinte
final = []
for nome, arqs, tot in lotes:
    if final and final[-1][2] + tot < 3000 and not nome.startswith("raiz_jogo"):
        a = final.pop(); final.append((a[0] + "+" + nome, a[1] + arqs, a[2] + tot))
    else: final.append((nome, arqs, tot))
for nome, arqs, tot in final:
    open(os.path.join(OUT, nome + ".txt"), "w", encoding="utf-8").write("\n".join(arqs) + "\n")
    print(f"{nome:45s} {len(arqs):3d} arquivos {tot:6d} linhas")
print(len(final), "lotes")
