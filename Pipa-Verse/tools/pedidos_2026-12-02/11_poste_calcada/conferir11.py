# -*- coding: utf-8 -*-
# ITEM 11 — conferência contra regressão (só disco). Sai 1 se o defeito voltar:
#   * algum poste do plano que foi para a beira voltou para o meio da calçada (posição na cena fonte ≠ posição planejada > 0,3 m);
#   * algum vão Fios_RE_I11_* do plano sumiu da cena fonte (poste de energia de novo sem fio);
#   * algum poste novo Poste_RE_0916+ do plano sumiu.
# Uso: python conferir11.py   (lê ReeloCity.unity com ler_cena.py -> cena11_conf.pkl)
import os, sys, subprocess, re, math, pickle
AQUI = os.path.dirname(os.path.abspath(__file__))
subprocess.run([sys.executable, os.path.join(AQUI, "ler_cena.py"), os.path.join(AQUI, "cena11_conf.pkl")], check=True)
import base02
C = pickle.load(open(os.path.join(AQUI, "cena11_conf.pkl"), "rb"))
base02.gos, base02.trs, base02.pis, base02.strip_tr, base02.mf = C["gos"], C["trs"], C["pis"], C["strip_tr"], C["mf"]
base02.cache.clear()
from base02 import trs, caminho, mundo, nome_go
plano = [l.rstrip("\n").split("|") for f in ("plano11_unity.txt", "plano11b_unity.txt", "plano11c_unity.txt", "plano11d_unity.txt")
         for l in open(os.path.join(AQUI, f), encoding="utf-8") if l.strip()]
ult = {}
for l in plano:
    if l[0] == "M": ult[l[1]] = l
plano = [l for l in plano if l[0] != "M" or ult[l[1]] is l]          # a última fase manda na posição final
tirados = {(l[1], l[2]) for l in plano if l[0] == "D"}                 # vão que saiu numa fase seguinte (D) não é cobrado
plano = [(["V"] + l[1:] + ["0"]) if l[0] == "R" else l for l in plano if l[0] != "D"]
plano = [l for l in plano if not (l[0] == "V" and (l[1], l[2]) in tirados)]
pos = {}; nomes = set()
for ti in trs:
    n = nome_go(ti); nomes.add(n)
    c = caminho(ti); W = mundo(ti); pos.setdefault(c, []).append((W[0, 3], W[2, 3]))
falhas = []
for l in plano:
    if l[0] == "M":
        p = pos.get(l[1], [])
        if len(p) != 1: falhas.append(f"poste {l[1]} não achado/repetido"); continue
        d = math.hypot(p[0][0] - float(l[2]), p[0][1] - float(l[4]))
        if d > 0.3: falhas.append(f"poste {l[1]} fora da beira planejada ({d:.2f} m)")
    elif l[0] == "P" and l[1] not in nomes: falhas.append(f"poste novo {l[1]} sumiu")
    elif l[0] == "V":
        n = "Fios_RE_I11_" + l[1].split("/")[-1] + "_" + l[2].split("/")[-1]
        if n not in nomes: falhas.append(f"vão {n} sumiu")
# nenhum poste de energia do modelo PosteGLB/LIB_Poste_rua/Postes fora da Vila sem fio (fase A + B)
import json
alvo = json.load(open(os.path.join(AQUI, "plano11.json"), encoding="utf-8"))["alvo"]
fios = " ".join(n for n in nomes if n.startswith("Fios_RE_I11_")) + " "
for c in alvo:
    if c in pos and not any(("_" + c.split("/")[-1] + s) in fios for s in ("_", " ")): falhas.append(f"poste de energia sem fio: {c}")
print(f"postes de energia do modelo PosteGLB fora da Vila conferidos: {sum(1 for c in alvo if c in pos)}")
print(f"ITEM 11 conferência: {len(plano)} linhas do plano, falhas {len(falhas)}")
for f in falhas[:50]: print("  FALHA:", f)
sys.exit(1 if falhas else 0)
