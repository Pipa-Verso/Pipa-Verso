# -*- coding: utf-8 -*-
"""Rodada LP (15/11): lê a ReeloCity.unity do DISCO (só leitura) e acha a posição no mundo das raízes Predio_Q* antigas que
sobraram (não trocadas por LP_*) — entrada das provas t07/t12 (paradas). Saída: predios_antigos.json."""
import re, json, numpy as np, sys
CENA = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
txt = open(CENA, encoding="utf-8", errors="replace").read()
blocos = re.split(r"\n--- !u!", txt)
go_nome, tr = {}, {}
for b in blocos:
    m = re.match(r"(\d+) &(-?\d+)", b)
    if not m: continue
    tipo, fid = m.group(1), m.group(2)
    if tipo == "1":
        n = re.search(r"\n  m_Name: (.*)", b); go_nome[fid] = n.group(1).strip() if n else ""
    elif tipo == "4":
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b)
        p = re.search(r"m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", b)
        r = re.search(r"m_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}", b)
        s = re.search(r"m_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", b)
        f = re.search(r"m_Father: \{fileID: (-?\d+)\}", b)
        if g and p and r and s and f:
            tr[fid] = (g.group(1), [float(x) for x in p.groups()], [float(x) for x in r.groups()], [float(x) for x in s.groups()], f.group(1))
def M(t):
    _, p, q, s, _ = t; x, y, z, w = q
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    A = np.eye(4); A[:3, :3] = R * np.array(s); A[:3, 3] = p; return A
def mundo(fid):
    A = np.eye(4); k = fid; caminho = []
    while k in tr and k != "0":
        A = M(tr[k]) @ A; caminho.append(go_nome.get(tr[k][0], "?")); k = tr[k][4]
    return A, "/".join(reversed(caminho))
saida = []
for fid, t in tr.items():
    n = go_nome.get(t[0], "")
    if re.fullmatch(r"Predio_Q\d+_\d+", n):
        A, c = mundo(fid); saida.append(dict(nome=n, caminho=c, p=[round(float(v), 2) for v in A[:3, 3]],
                                             yaw=round(float(np.degrees(np.arctan2(A[0, 2], A[2, 2]))) % 360, 1)))
saida.sort(key=lambda d: d["nome"])
json.dump(saida, open("predios_antigos.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
for d in saida: print(d)
print(len(saida), "raízes Predio_Q* antigas na cena")
