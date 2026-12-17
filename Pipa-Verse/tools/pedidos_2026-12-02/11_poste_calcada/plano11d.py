# -*- coding: utf-8 -*-
# ITEM 11 — fase D (02/12): Centro — fileiras de PosteGLB a 7–11 m da guia nas calçadas largas das quadras (o chão delas,
# Calcada_quadra_*, não está no malha.json; por isso a fase C as deixou). Mesmo caso do Poste_043/033 (fases B/C), que já foram
# para a beira: no meio da calçada -> beira (0,8 m da guia, braço para a rua).
# Vão I11 de poste movido: refeito (R) se passa na regra com a posição nova; senão sai (D) e o poste é religado (ligar(), postes
# novos se preciso). Saída: plano11d_unity.txt, plano11d.txt.
import os, sys, math, json
AQUI = os.path.dirname(os.path.abspath(__file__))
exec(open(os.path.join(AQUI, "plano11b.py"), encoding="utf-8").read().split("# 1) Poste_043")[0])
d0 = json.load(open(os.path.join(AQUI, "plano11.json"), encoding="utf-8"))
FB = [l.rstrip("\n").split("|") for f in ("plano11b_unity.txt", "plano11c_unity.txt")
      for l in open(os.path.join(AQUI, f), encoding="utf-8") if l.strip()]
for l in FB:
    if l[0] == "M": c = l[1]; T[c]["x"], T[c]["y"], T[c]["z"] = float(l[2]), float(l[3]), float(l[4])
    if l[0] == "V": VA.append((l[1], l[2]))
OUTROS[:] = [(cc, (T[cc]["x"] if cc in T else px), (T[cc]["z"] if cc in T else pz)) for cc, px, pz in OUTROS]; rebuild()
movidos = {m["caminho"] for m in d0["mover"]} | {l[1] for l in FB if l[0] == "M"}
cand = [c for c, a in d0["alvo"].items() if a.get("d_guia", 0) > 1.5 and c not in movidos and "/Bairro_Centro/" in c]
out = []; plano = []; mexe = []
for c in sorted(cand):
    d = T[c]; q = Point(d["x"], d["z"]); pg = nearest_points(q, ASF_B)[1]; dg = q.distance(pg)
    if PRED8.intersects(LineString([(d["x"], d["z"]), (pg.x, pg.y)])):
        out.append(f"{c.split('/')[-1]}: {dg:.2f} m da guia, prédio entre ele e a guia — não é a calçada desta rua, fica"); continue
    p, rua, dt = beira(c, 12.0)
    if not p:
        out.append(f"{c.split('/')[-1]}: {dg:.2f} m da guia, beira sem lugar livre em ±12 m"); continue
    mover(c, p, rua); mexe.append(c)
    out.append(f"{c.split('/')[-1]}: {dg:.2f} m da guia -> beira ({p[0]:.2f}, {p[1]:.2f}) corrido {dt} m")
def pos(n): return P(n) if n in T else (REDE.get(n) or REDE_A.get(n))
SAI = set()
# medir da fase D (18:27): 044–RE_0471 telecom a 2,31 m do que está embaixo; 039–RE_0856 bate no Elevador_T6 (torre: não mexer)
RECUSA_D = {("Poste_044", "Poste_RE_0471"), ("Poste_039", "Poste_RE_0856")}
BATEU_UNITY.append((277.3, 389.8))
RECUSADOS_EXTRA.append(((445.16, 397.06), tuple(RE["Poste_RE_0471"][:2])))
for a, b in VA:
    if a in mexe or b in mexe:
        m = vao(pos(a), pos(b), "ilha")
        if (a.split("/")[-1], b.split("/")[-1]) in RECUSA_D: m = "recusado no medir do Unity (fase D)"
        out.append(f"   vão {a.split('/')[-1]}–{b.split('/')[-1]}: {m or 'ok (refeito)'}")
        if m is None: plano.append(f"R|{a}|{b}")
        else: plano.append(f"D|{a}|{b}"); SAI.add((a, b))
FICA = [v for v in VA if v not in SAI]
for c in mexe:
    if not any(c in v for v in FICA):
        lig.discard(c); cam, nos, custo = ligar(c)
        if cam: out.append(f"   {c.split('/')[-1]} religado:"); registrar(c, cam, nos); lig.add(c)
        else: out.append(f"   {c.split('/')[-1]}: SEM LIGAÇÃO")
open(os.path.join(AQUI, "plano11d.txt"), "w", encoding="utf-8").write("ITEM 11 fase D\n" + "\n".join(out) + "\n")
open(os.path.join(AQUI, "plano11d_unity.txt"), "w", encoding="utf-8").write("\n".join(plano) + "\n")
print("\n".join(out))
