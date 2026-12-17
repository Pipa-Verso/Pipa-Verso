# -*- coding: utf-8 -*-
# T26 b19_escada: SÓ LEITURA. Confere, pelo YAML das cenas, se o desenho Casa_*_EscadaMao_<id> (cenas Perto_*) fica no mesmo lugar
# da escada de agarrar EscadasMao/EscadaMao_<id> (Gerado/Cidade/ReeloCity.unity) e do plano (tools/escadas_mao_plano.json).
# Lugar do desenho = Transform no mundo (cadeia de pais) + m_LocalReferencePoint do LODGroup (centro da caixa da malha) e m_Size.
# Lugar da de agarrar = centro das 2 caixas "lateral" (BoxCollider) — a malha dela está num .asset, não lida aqui.
#   python duplicado.py  ->  duplicado.txt
import os, re, io, glob, json, math
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; P = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse"); AQUI = os.path.dirname(os.path.abspath(__file__))
PLANO = {e["id"]: e for e in json.load(io.open(os.path.join(RAIZ, "tools", "escadas_mao_plano.json"), encoding="utf-8-sig"))["escadas"]}
V3 = r"\{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)"
Q4 = r"\{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+), w: ([-\d.e]+)\}"


def rot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    tx, ty, tz = 2 * (y * vz - z * vy), 2 * (z * vx - x * vz), 2 * (x * vy - y * vx)
    return (vx + w * tx + (y * tz - z * ty), vy + w * ty + (z * tx - x * tz), vz + w * tz + (x * ty - y * tx))


def ler(cam):
    txt = io.open(cam, encoding="utf-8", errors="replace").read(); go = {}; tr = {}; trgo = {}; lod = {}; rend = {}
    for d in re.split(r"(?m)^(?=--- !u!)", txt):
        m = re.match(r"--- !u!(\d+) &(-?\d+)", d)
        if not m: continue
        tipo, fid = m.groups(); g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d)
        if tipo == "1":
            n = re.search(r"(?m)^  m_Name: (.*)$", d); go[fid] = n.group(1).strip() if n else ""
        elif tipo == "4" and g:
            p = re.search(r"m_LocalPosition: " + V3, d); q = re.search(r"m_LocalRotation: " + Q4, d); s = re.search(r"m_LocalScale: " + V3, d); f = re.search(r"m_Father: \{fileID: (-?\d+)\}", d)
            tr[fid] = (tuple(map(float, p.groups())), tuple(map(float, q.groups())), tuple(map(float, s.groups())), f.group(1) if f else "0", g.group(1)); trgo[g.group(1)] = fid
        elif tipo == "205" and g:
            c = re.search(r"m_LocalReferencePoint: " + V3, d); s = re.search(r"m_Size: ([-\d.e]+)", d); n = len(re.findall(r"screenRelativeHeight", d))
            lod[g.group(1)] = (tuple(map(float, c.groups())), float(s.group(1)), n)
        elif tipo == "23" and g:
            e = re.search(r"m_Enabled: (\d)", d); rend[g.group(1)] = e.group(1) if e else "?"
        elif tipo == "65" and g:
            c = re.search(r"m_Center: " + V3, d); lod.setdefault("box", {})[g.group(1)] = tuple(map(float, c.groups())) if c else (0, 0, 0)

    def mundo(t, v):
        while t in tr:
            p, q, s, pai, _ = tr[t]; v = rot(q, (v[0] * s[0], v[1] * s[1], v[2] * s[2])); v = (v[0] + p[0], v[1] + p[1], v[2] + p[2]); t = pai
        return v
    return go, tr, trgo, lod, rend, mundo


L = []; des = {}
for cam in sorted(glob.glob(os.path.join(P, "Gerado", "Cidade", "Setores", "Perto_*.unity"))):
    if "EscadaMao" not in io.open(cam, encoding="utf-8", errors="replace").read(): continue
    go, tr, trgo, lod, rend, mundo = ler(cam)
    for g, nome in go.items():
        m = re.match(r"Casa_.+_EscadaMao_(\d+)$", nome)
        if not m or g not in trgo: continue
        ref, tam, niveis = lod.get(g, ((0, 0, 0), 0.0, 0))
        des[int(m.group(1))] = (nome, os.path.basename(cam), mundo(trgo[g], (0, 0, 0)), mundo(trgo[g], ref), tam, niveis, rend.get(g, "?"), g in lod)
go, tr, trgo, lod, rend, mundo = ler(os.path.join(P, "Gerado", "Cidade", "ReeloCity.unity"))
aga = {}; filhos = {}
for t, (p, q, s, pai, g) in tr.items(): filhos.setdefault(pai, []).append(t)
for g, nome in go.items():
    m = re.match(r"EscadaMao_(\d+)$", nome)
    if not m or g not in trgo: continue
    cs = [mundo(f, lod.get("box", {}).get(tr[f][4], (0, 0, 0))) for f in filhos.get(trgo[g], []) if go.get(tr[f][4]) == "lateral"]
    if cs: aga[int(m.group(1))] = (tuple(sum(c[i] for c in cs) / len(cs) for i in range(3)), rend.get(g, "sem MeshRenderer"), len(cs))
pior_h = pior_v = 0.0; n_ok = 0; n_niv = {}; rd = {}; ra = {}
for i in sorted(PLANO):
    e = PLANO[i]; esp = (e["px"] + e["nx"] * e["afasta"], (e["topo"] + e["chao"]) / 2, e["pz"] + e["nz"] * e["afasta"])
    d = des.get(i); a = aga.get(i)
    if not d or not a: L.append("  %d: FALTA %s" % (i, "o desenho" if not d else "a de agarrar")); continue
    c = d[3]; dh = math.hypot(c[0] - a[0][0], c[2] - a[0][2]); dv = abs(c[1] - a[0][1]); dp = math.hypot(a[0][0] - esp[0], a[0][2] - esp[2])
    pior_h = max(pior_h, dh); pior_v = max(pior_v, dv); n_ok += 1 if dh <= 0.30 and dv <= 0.5 else 0; n_niv[d[5]] = n_niv.get(d[5], 0) + 1; rd[d[6]] = rd.get(d[6], 0) + 1; ra[a[1]] = ra.get(a[1], 0) + 1
    L.append("  %d %-26s %-18s desenho: transform (%.2f, %.2f, %.2f), centro da caixa (%.2f, %.2f, %.2f), tamanho %.2f, níveis de LOD %d, renderer ligado %s | agarrar: centro das %d laterais (%.2f, %.2f, %.2f), renderer ligado %s, a %.3f m do plano | distância desenho x agarrar: %.3f m no plano, %.3f m na altura (altura da escada %.2f)"
             % (i, d[0], d[1], d[2][0], d[2][1], d[2][2], c[0], c[1], c[2], d[4], d[5], d[6], a[2], a[0][0], a[0][1], a[0][2], a[1], dp, dh, dv, e["topo"] - e["chao"]))
res = ["DUPLICADO? desenho Casa_*_EscadaMao_<id> (Perto_*) x escada de agarrar EscadasMao/EscadaMao_<id> (Gerado/Cidade/ReeloCity.unity) x plano",
       "plano %d; desenhos achados %d; de agarrar achadas %d" % (len(PLANO), len(des), len(aga)),
       "no mesmo lugar (centro da caixa do desenho a <= 0,30 m no plano e <= 0,5 m na altura do centro das laterais): %d de %d; pior distância no plano %.3f m; pior na altura %.3f m" % (n_ok, len(PLANO), pior_h, pior_v),
       "níveis de LOD do LODGroup do desenho: %s;  MeshRenderer do desenho ligado: %s;  MeshRenderer da de agarrar ligado: %s" % (n_niv, rd, ra), ""]
io.open(os.path.join(AQUI, "duplicado.txt"), "w", encoding="utf-8").write("\n".join(res + L) + "\n")
print("\n".join(res)); print("\n".join(L[:3]))
