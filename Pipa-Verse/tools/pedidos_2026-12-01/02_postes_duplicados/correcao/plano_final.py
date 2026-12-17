# -*- coding: utf-8 -*-
# Item 02 (02/12/2026): plano final para o aplicador item02_aplicar.cs (pela conta, sem Unity).
#  - confere os vãos religados (I08c colados e RE_0419 -> RE_0433) pela mesma regra dos becos (T12 + prédio + não passa em poste);
#  - braço da luminária dos 2 postes novos dos becos virado para o asfalto mais perto (como o I08c);
#  - grava plano_unity.txt (linhas V|..., P|...) que o aplicador lê.
import math, json
exec(open("becos_plano.py", encoding="utf-8").read().split("out, uni = [], []")[0])
from shapely.geometry import Point
from shapely.ops import nearest_points
def ok(a, b):
    L = math.dist(a[:2], b[:2])
    if L < 3 or L > 40: return "comprimento"
    g["MODO2"]["ativo"] = False
    return None if g["vao_ok"](a, b) is None else escada(a, b)
def q(n): return (P[n]["x"], P[n]["z"], P[n]["y"])
L = []; txt = []
# 1) religar os I08c colados e o RE_0419 juntado no RE_0433
for a, b in [("Poste_RE_0770", "Poste_RE_0493"), ("Poste_RE_0815", "Poste_RE_0796"), ("Poste_RE_0428", "Poste_RE_0421"), ("Poste_RE_0415", "Poste_RE_0433")]:
    m = ok(q(a), q(b)); txt.append(f"religar {a} - {b}: L {math.dist(q(a)[:2], q(b)[:2]):.1f} m -> {m or 'OK'}")
    if m is None: L.append(f"V|{a}|{b}")
# 2) becos: vãos diretos (becos_plano.txt) + 2 postes novos (becos_ponte.txt)
for a, b in [("PosteEnergia_LN_039", "Poste_RE_0431"), ("PosteEnergia_LN_044", "Poste_RE_0403"), ("PosteEnergia_LN_045", "Poste_RE_0411")]:
    m = ok(q(a), q(b)); txt.append(f"beco {a} - {b}: L {math.dist(q(a)[:2], q(b)[:2]):.1f} m -> {m or 'OK'}")
    if m is None: L.append(f"V|{a}|{b}")
novos = {"Poste_RE_0914": ("PosteEnergia_LN_041", (101.0, 373.0, 12.4), "Poste_RE_0446"),
         "Poste_RE_0915": ("PosteEnergia_LN_043", (-101.5, 304.5, 2.272), "Poste_RE_0404")}
for n, (beco, Q, re_) in novos.items():
    m1 = ok(q(beco), Q); m2 = ok(Q, q(re_))
    a_, b_ = nearest_points(Point(Q[0], Q[1]), g["RG"].ASF)
    br = (b_.x - Q[0], b_.y - Q[1]); nb = math.hypot(*br) or 1.0
    txt.append(f"novo {n} em ({Q[0]}; {Q[1]}; chão {Q[2]}): {beco} -> {m1 or 'OK'} ({math.dist(q(beco)[:2], Q[:2]):.1f} m); {re_} -> {m2 or 'OK'} ({math.dist(Q[:2], q(re_)[:2]):.1f} m); asfalto a {nb:.1f} m")
    if m1 is None and m2 is None:
        L.append(f"P|{n}|{Q[0]:.3f}|{Q[2]:.3f}|{Q[1]:.3f}|{br[0] / nb:.4f}|{br[1] / nb:.4f}")
        L.append(f"V|{beco}|{n}"); L.append(f"V|{n}|{re_}")
open("plano_unity.txt", "w", encoding="utf-8").write("\n".join(L) + "\n")
open("plano_final.txt", "w", encoding="utf-8").write("\n".join(txt) + "\n\n" + "\n".join(L) + "\n")
print("\n".join(txt)); print("\n".join(L))
