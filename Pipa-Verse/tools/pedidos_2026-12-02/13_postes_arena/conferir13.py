# Item 13 (02/12/2026): conferência contra regressão, lendo a cena fonte DO DISCO (sem Unity).
# REPROVA se: algum poste de luz da calçada interna da Arena (Poste_39..79 do item 13) voltar em Bairro_Arena/Mobiliario;
# a fileira da calçada externa (Poste_00..38) mudar de quantidade (36); ou o gerador fase5_paisagismo.py voltar a pôr poste na
# calçada interna. Uso: python conferir13.py   (sai com código 1 se reprovar)
import os, re, subprocess, sys
AQUI = os.path.dirname(os.path.abspath(__file__))
subprocess.run([sys.executable, os.path.join(AQUI, "ler_cena.py"), os.path.join(AQUI, "cena13.pkl")], check=True, cwd=AQUI)
sys.path.insert(0, AQUI)
from base02 import trs, gos, caminho, ativo
SAI = set(re.findall(r'"(Poste_\d+)"', open(os.path.join(AQUI, "item13_aplicar.cs"), encoding="utf-8").read().split("LUZ_SAI")[1].split("};")[0]))
falhas, ext = [], 0
for ti, (g, fa, p, r, s) in trs.items():
    n = gos[g][0]
    if caminho(fa) != "ReeloCityBairros/Bairro_Arena/Mobiliario" or not n.startswith("Poste_"): continue
    if n in SAI: falhas.append(f"{n} voltou (ativo={ativo(ti)})")
    elif int(n[6:]) < 39: ext += 1
if ext != 36: falhas.append(f"calçada externa com {ext} postes (eram 36)")
ger = open("D:/Pipa Verse/Pipa-Verse/tools/arena/fase5_paisagismo.py", encoding="utf-8").read()
if "deslocar(COMPLEXO, 1.5)" in ger: falhas.append("gerador fase5_paisagismo.py voltou a pôr postes na calçada interna")
print(f"SAI={len(SAI)} externa={ext}")
print("REPROVADO:\n  " + "\n  ".join(falhas) if falhas else "APROVADO: fileira repetida da calçada interna da Arena não existe; externa intacta; gerador sem o bloco")
sys.exit(1 if falhas else 0)
