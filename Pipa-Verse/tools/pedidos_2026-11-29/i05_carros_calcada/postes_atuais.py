# -*- coding: utf-8 -*-
# i05 (30/11/2026) — postes de HOJE (cenas Perto_* regeradas em 26/11, depois do P05 que tirou postes do asfalto) x trânsito x vagas.
# LEVE: lê uma cena de setor por vez (≈0,5 MB cada), guarda só os postes; recusa com tools/.PARAR_MEMORIA.
#  1) todo objeto com "poste" no nome e um colisor (CapsuleCollider/BoxCollider/MeshCollider) -> posição no mundo (cadeia de pais)
#  2) distância de cada poste ao eixo de faixa/conversão do rede_trafego.json: < 0,95 (meia-largura do carro) + 0,20 (raio do
#     poste) = 1,15 m -> o carro do trânsito passa por dentro do poste
#  3) distância de cada vaga escolhida pelo VagasEstacionados (logs) ao poste mais perto, dentro da caixa do carro
# Saída: postes_atuais.json e o texto na tela (o PROVA copia).
import os, re, sys, glob, json, math
RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
SET = os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/Setores")
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?", re.M)
num = r"(-?[\d.e+-]+)"
rxp = re.compile(r"m_LocalPosition: \{x: %s, y: %s, z: %s\}" % (num, num, num))
rxr = re.compile(r"m_LocalRotation: \{x: %s, y: %s, z: %s, w: %s\}" % (num, num, num, num))
rxs = re.compile(r"m_LocalScale: \{x: %s, y: %s, z: %s\}" % (num, num, num))

def qrot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    tx, ty, tz = 2 * (y * vz - z * vy), 2 * (z * vx - x * vz), 2 * (x * vy - y * vx)
    return (vx + w * tx + (y * tz - z * ty), vy + w * ty + (z * tx - x * tz), vz + w * tz + (x * ty - y * tx))
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)

postes = []
for f in sorted(glob.glob(os.path.join(SET, "Perto_*.unity"))):
    txt = open(f, encoding="utf-8", errors="replace").read()
    parts = cab.split(txt); del txt
    gos = {}; tr = {}; col = set()
    for k in range(1, len(parts), 4):
        t, i, body = parts[k], parts[k + 1], parts[k + 3]
        if t == "1":
            m = re.search(r"m_Name: (.*)", body); gos[i] = m.group(1).strip() if m else ""
        elif t == "4":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body); p = re.search(r"m_Father: \{fileID: (-?\d+)\}", body)
            P = rxp.search(body); R = rxr.search(body); S = rxs.search(body)
            if g and P and R and S:
                tr[i] = (g.group(1), p.group(1) if p else "0", tuple(map(float, P.groups())), tuple(map(float, R.groups())), tuple(map(float, S.groups())))
        elif t in ("136", "65", "64"):
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body); en = re.search(r"m_Enabled: (\d)", body)
            if g and (en is None or en.group(1) == "1"): col.add(g.group(1))
    del parts
    go2tr = {v[0]: k for k, v in tr.items()}
    def mundo(tid):
        cad = []; cur = tid
        for _ in range(40):
            if cur not in tr: break
            cad.append(tr[cur]); cur = tr[cur][1]
            if cur == "0": break
        pos = (0.0, 0.0, 0.0); rot = (0.0, 0.0, 0.0, 1.0); esc = (1.0, 1.0, 1.0)
        for (_, _, lp, lr, ls) in reversed(cad):
            v = qrot(rot, (lp[0] * esc[0], lp[1] * esc[1], lp[2] * esc[2]))
            pos = (pos[0] + v[0], pos[1] + v[1], pos[2] + v[2]); rot = qmul(rot, lr); esc = (esc[0] * ls[0], esc[1] * ls[1], esc[2] * ls[2])
        return pos
    for go, nome in gos.items():
        # 30/11: o poste de luz que foi para a cena de setor deixa o colisor no núcleo (<nome>_colisor); conta o visual também
        if not nome.lower().startswith("poste") or go not in go2tr: continue
        p = mundo(go2tr[go])
        postes.append({"nome": nome, "cena": os.path.basename(f)[:-6], "pos": [round(p[0], 2), round(p[1], 2), round(p[2], 2)], "colisor_aqui": go in col})
json.dump(postes, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "postes_atuais.json"), "w", encoding="utf-8"), indent=0)
postes = list({(p["nome"], round(p["pos"][0], 1), round(p["pos"][2], 1)): p for p in postes}.values())
print("== postes (nome começa com Poste) nas cenas Perto_* de hoje: %d" % len(postes))

R = json.load(open(os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"), encoding="utf-8"))
segs = []
for tipo, lst in (("faixa", R["faixas"]), ("conversão", R["conexoes"])):
    for f in lst:
        for a, b in zip(f["pts"], f["pts"][1:]):
            if a != b: segs.append((a[0], a[1], b[0], b[1], tipo))
CEL = 16.0; grade = {}
for s in segs:
    for x in range(int(math.floor(min(s[0], s[2]) / CEL)) - 1, int(math.floor(max(s[0], s[2]) / CEL)) + 2):
        for z in range(int(math.floor(min(s[1], s[3]) / CEL)) - 1, int(math.floor(max(s[1], s[3]) / CEL)) + 2):
            grade.setdefault((x, z), []).append(s)
def dseg(px, pz, s):
    ax, az, bx, bz = s[:4]; dx, dz = bx - ax, bz - az; L2 = dx * dx + dz * dz
    t = 0.0 if L2 < 1e-9 else max(0.0, min(1.0, ((px - ax) * dx + (pz - az) * dz) / L2))
    return math.hypot(ax + dx * t - px, az + dz * t - pz)
LIM = 0.95 + 0.20
perto = []
for p in postes:
    x, z = p["pos"][0], p["pos"][2]
    c = grade.get((int(math.floor(x / CEL)), int(math.floor(z / CEL))), [])
    if not c: continue
    s = min(c, key=lambda s: dseg(x, z, s)); d = dseg(x, z, s)
    if d < LIM: perto.append((p, d, s[4]))
print("== postes a < %.2f m (meia-largura do carro 0,95 + raio do poste 0,20) do eixo de uma faixa/conversão do trânsito: %d" % (LIM, len(perto)))
for p, d, t in sorted(perto, key=lambda x: x[1]): print("   %-32s %-13s (%.1f, %.2f, %.1f)  %.2f m de %s" % (p["nome"], p["cena"], p["pos"][0], p["pos"][1], p["pos"][2], d, t))

rx = re.compile(r"(carro_\w+) \((\w+)\) foi para a vaga: \(([-\d.]+), ([-\d.]+), ([-\d.]+)\) → \(([-\d.]+), ([-\d.]+), ([-\d.]+)\)")
vis = {}
for d_, _, fs in os.walk(os.path.join(RAIZ, "tools")):
    if "i05_carros_calcada" in d_ or ".git" in d_: continue
    for fn in fs:
        if not (fn.endswith(".log") or fn.endswith(".txt")): continue
        try:
            with open(os.path.join(d_, fn), encoding="utf-8", errors="ignore") as h:
                for ln in h:
                    if "foi para a vaga" in ln:
                        m = rx.search(ln)
                        if m: vis[(m.group(1), m.group(2), float(m.group(6)), float(m.group(8)))] = float(m.group(7)) - float(m.group(4))
        except OSError: pass
def eixo(x, z):
    c = grade.get((int(math.floor(x / CEL)), int(math.floor(z / CEL))), [])
    if not c: return (1.0, 0.0)
    s = min(c, key=lambda s: dseg(x, z, s)); dx, dz = s[2] - s[0], s[3] - s[1]; L = math.hypot(dx, dz) or 1.0
    return (dx / L, dz / L)
HL, HW, RP = 2.15, 0.90, 0.20   # meio-comprimento e meia-largura de um carro médio (carros_medidas: 4,0–4,5 x 1,7–1,9 m), raio do poste
print("== vagas escolhidas pelo VagasEstacionados (logs) com um poste de HOJE dentro da caixa do carro (%.2f x %.2f m + raio %.2f):" % (2 * HL, 2 * HW, RP))
n = 0
for (nome, mod, x, z), dy in sorted(vis.items()):
    u = eixo(x, z)
    for p in postes:
        qx, qz = p["pos"][0] - x, p["pos"][2] - z
        if abs(qx) > 4 or abs(qz) > 4: continue
        al = qx * u[0] + qz * u[1]; tr_ = -qx * u[1] + qz * u[0]
        if abs(al) < HL + RP and abs(tr_) < HW + RP:
            n += 1; print("   %s (%s) em (%.1f, %.1f) dy %+.1f  <->  %s %s (%.1f, %.2f, %.1f): %.2f m ao longo, %.2f m de lado" % (nome, mod, x, z, dy, p["nome"], p["cena"], p["pos"][0], p["pos"][1], p["pos"][2], al, tr_))
print("   total: %d pares carro x poste" % n)
