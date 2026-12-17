# t17 rodada17 (16/11/2026) — FORA DO UNITY, só leitura: das 47 escadas do Resources/escadas_novas.json, quais ainda têm algo de escada
# na cena/setores no lugar do lance. Lê o YAML de Cenas/ReeloCity.unity e de Gerado/Cidade/Setores/Perto_*.unity e Medio_*.unity
# (GameObjects, Transforms com pai/giro/escala → posição no mundo; PrefabInstance → posição e nome do prefab de origem pelo GUID).
# Para cada lance: objetos a ≤ (meio comprimento + 1,5 m) do centro do lance no plano e com altura entre base−1 m e topo+1 m;
# "ESCADA" se algum tem escad/degrau/stair/escadaria no nome (ou no prefab); senão lista os 5 mais perto (para ver se a escada virou
# parte de outra malha, ex. casa LP). Saída: escadas_orfas.txt. Uso (de tools/): python -I agentes_12-11/t17_andar/rodada17/escadas_orfas.py
import os, re, json, math, glob, io, sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
ESC = json.load(open(A + "/PipaVerse/Resources/escadas_novas.json", encoding="utf-8"))["escadas"]
AQUI = os.path.dirname(os.path.abspath(__file__))
# GUID → caminho (só prefabs/modelos, para nomear PrefabInstance)
guid = {}
for m in glob.glob(A + "/**/*.prefab.meta", recursive=True) + glob.glob(A + "/**/*.fbx.meta", recursive=True) + glob.glob(A + "/**/*.glb.meta", recursive=True):
    try:
        g = re.search(r"^guid: (\w+)", open(m, encoding="utf-8", errors="ignore").read(), re.M)
        if g: guid[g.group(1)] = os.path.basename(m[:-5])
    except Exception: pass
V3 = re.compile(r"\{x: ([-\de.]+), y: ([-\de.]+), z: ([-\de.]+)(?:, w: ([-\de.]+))?\}")
def qrot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    ix = w * vx + y * vz - z * vy; iy = w * vy + z * vx - x * vz; iz = w * vz + x * vy - y * vx; iw = -x * vx - y * vy - z * vz
    return (ix * w + iw * -x + iy * -z - iz * -y, iy * w + iw * -y + iz * -x - ix * -z, iz * w + iw * -z + ix * -y - iy * -x)
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)
CHAVE = re.compile(r"escad|degrau|stair|escadaria", re.I)
asset_de = {}
for m in glob.glob(A + "/PipaVerse/Gerado/MalhasSetor/*.asset.meta"):
    g = re.search(r"^guid: (\w+)", open(m, encoding="utf-8", errors="ignore").read(), re.M)
    if g: asset_de[g.group(1)] = m[:-5]
_bb = {}
def aabb(g):
    if g in _bb: return _bb[g]
    r = None; p = asset_de.get(g)
    if p:
        with open(p, encoding="utf-8", errors="ignore") as fh:
            for ln in fh:
                if "m_LocalAABB" in ln:
                    c = V3.search(next(fh)); e = V3.search(next(fh))
                    if c and e: r = (tuple(float(x) for x in c.groups()[:3]), tuple(float(x) for x in e.groups()[:3]))
                    break
    _bb[g] = r; return r
def ler(cena):
    txt = open(cena, encoding="utf-8", errors="ignore").read()
    docs = re.split(r"^--- !u!(\d+) &(-?\d+)[^\n]*\n", txt, flags=re.M)
    go, tr, pi, mf = {}, {}, [], {}
    for k in range(1, len(docs) - 2, 3):
        tipo, fid, corpo = docs[k], docs[k + 1], docs[k + 2]
        if tipo == "1":
            m = re.search(r"m_Name: (.*)", corpo); go[fid] = m.group(1).strip() if m else "?"
        elif tipo in ("4", "224"):
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)", corpo); f = re.search(r"m_Father: \{fileID: (-?\d+)", corpo)
            p = re.search(r"m_LocalPosition: " + V3.pattern, corpo); r = re.search(r"m_LocalRotation: " + V3.pattern, corpo); s = re.search(r"m_LocalScale: " + V3.pattern, corpo)
            if g and p:
                tr[fid] = dict(go=g.group(1), pai=f.group(1) if f else "0", p=tuple(float(x) for x in p.groups()[:3]),
                              r=tuple(float(x) for x in r.groups()) if r and r.group(4) else (0, 0, 0, 1), s=tuple(float(x) for x in s.groups()[:3]) if s else (1, 1, 1))
        elif tipo == "33":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)", corpo); mm = re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)", corpo)
            if g and mm: mf[g.group(1)] = mm.group(2)
        elif tipo == "1001":
            src = re.search(r"m_SourcePrefab: \{fileID: \d+, guid: (\w+)", corpo); pai = re.search(r"m_TransformParent: \{fileID: (-?\d+)", corpo)
            pos = {}
            for ax in "xyz":
                mm = re.search(r"propertyPath: m_LocalPosition\." + ax + r"\s+value: ([-\de.]+)", corpo)
                if mm: pos[ax] = float(mm.group(1))
            nome = re.search(r"propertyPath: m_Name\s+value: (.*)", corpo)
            pi.append(dict(nome=(nome.group(1).strip() if nome else "") or (guid.get(src.group(1), "?") if src else "?"), prefab=guid.get(src.group(1), "?") if src else "?",
                           pai=pai.group(1) if pai else "0", p=(pos.get("x", 0.0), pos.get("y", 0.0), pos.get("z", 0.0))))
    memo = {}
    def mundo(fid, prof=0):
        if fid in memo: return memo[fid]
        t = tr.get(fid)
        if t is None or prof > 60: return ((0.0, 0.0, 0.0), (0, 0, 0, 1), (1, 1, 1))
        if t["pai"] in ("0", "") or t["pai"] not in tr: res = (t["p"], t["r"], t["s"])
        else:
            pp, pr, ps = mundo(t["pai"], prof + 1)
            lp = tuple(a * b for a, b in zip(t["p"], ps)); wp = qrot(pr, lp); res = (tuple(a + b for a, b in zip(pp, wp)), qmul(pr, t["r"]), tuple(a * b for a, b in zip(ps, t["s"])))
        memo[fid] = res; return res
    cam = {}
    def caminho(fid, prof=0):
        if fid in cam: return cam[fid]
        t = tr.get(fid); 
        if t is None or prof > 60: return ""
        n = go.get(t["go"], "?"); pai = caminho(t["pai"], prof + 1) if t["pai"] in tr else ""
        cam[fid] = (pai + "/" + n) if pai else n; return cam[fid]
    objs = []
    for fid, t in tr.items():
        nome = caminho(fid); wp, wr, ws = mundo(fid); ext = (0.0, 0.0, 0.0)
        g = mf.get(t["go"])
        if g and CHAVE.search(nome):
            bb = aabb(g)
            if bb:
                c, e = bb; c = tuple(a * b for a, b in zip(c, ws)); wc = qrot(wr, c); wp = tuple(a + b for a, b in zip(wp, wc))
                m = max(abs(e[0] * ws[0]), abs(e[2] * ws[2])); ext = (m, abs(e[1] * ws[1]), m)   # giro ignorado: maior lado no plano
        objs.append((nome, wp, os.path.basename(cena), ext))
    for p in pi:
        base = mundo(p["pai"])[0] if p["pai"] in tr else (0.0, 0.0, 0.0)
        pr = mundo(p["pai"])[1] if p["pai"] in tr else (0, 0, 0, 1)
        w = qrot(pr, p["p"]); objs.append((p["nome"] + " [prefab " + p["prefab"] + "]", tuple(a + b for a, b in zip(base, w)), os.path.basename(cena), (0.0, 0.0, 0.0)))
    return objs
cenas = [A + "/PipaVerse/Cenas/ReeloCity.unity"] + sorted(glob.glob(A + "/PipaVerse/Gerado/Cidade/Setores/Perto_*.unity")) + sorted(glob.glob(A + "/PipaVerse/Gerado/Cidade/Setores/Medio_*.unity"))
# só as células perto das escadas (x −100…100, z −100…60) para não ler as 2170
def perto(c):
    m = re.search(r"_(-?\d+)_(-?\d+)\.unity$", c)
    return True if not m else True
objs = []
for c in cenas:
    try: objs += ler(c)
    except Exception as ex: print("erro lendo", c, ex)
print(f"{len(objs)} objetos em {len(cenas)} cenas")
CHAVE = re.compile(r"escad|degrau|stair|escadaria", re.I)
saida = []; orfas = []; so_colisor = []
for e in ESC:
    dx, dz = e["dx"], e["dz"]; sm = (e["sIni"] + e["sFim"]) * 0.5
    cx, cz = e["ox"] + dx * sm, e["oz"] + dz * sm; topo = e["baseY"] + e["espelho"] * e["degraus"]
    raio = (e["sFim"] - e["sIni"]) * 0.5 + 1.5
    viz = []
    for nome, p, cena, ex in objs:
        d = max(0.0, math.hypot(p[0] - cx, p[2] - cz) - ex[0])
        if d <= max(raio, 3.0) and e["baseY"] - 1.0 <= p[1] + ex[1] and p[1] - ex[1] <= topo + 1.0: viz.append((d, nome, cena, p))
    viz.sort()
    esc0 = [v for v in viz if CHAVE.search(v[1])]
    # colisor (…/colisao/…) e marcador de mapa (Pontos/Pois) não são escada que se vê
    esc = [v for v in esc0 if not re.search(r"/colis|colisor|/Pois/|^Pontos/", v[1], re.I)]
    so_col = [v for v in esc0 if re.search(r"/colis|colisor", v[1], re.I)]
    if not esc:
        orfas.append(e["id"]); (so_colisor.append(e["id"]) if so_col else None)
        saida.append(f"lance {e['id']} ({cx:.1f}, {e['baseY']:.2f}…{topo:.2f}, {cz:.1f}) {e['degraus']} degraus: SEM MALHA DE ESCADA que se vê" +
                     (f" (só o COLISOR: {so_col[0][1][-70:]})" if so_col else "") + " — mais perto: " +
                     ("; ".join(f"{v[1][-60:]} {v[0]:.1f} m ({v[2]})" for v in viz if v not in esc0)[:500] if viz else "nada"))
        continue
    if esc:
        saida.append(f"lance {e['id']} ({cx:.1f}, {e['baseY']:.2f}…{topo:.2f}, {cz:.1f}) {e['degraus']} degraus: ESCADA VISÍVEL — {esc[0][1][-90:]} a {esc[0][0]:.1f} m ({esc[0][2]}; {len(esc)} objetos de escada, {len(so_col)} colisores)")
    else:
        orfas.append(e["id"])
        saida.append(f"lance {e['id']} ({cx:.1f}, {e['baseY']:.2f}…{topo:.2f}, {cz:.1f}) {e['degraus']} degraus: SEM objeto de escada no lugar — mais perto: " +
                     ("; ".join(f"{v[1]} {v[0]:.1f} m ({v[2]})" for v in viz[:5]) if viz else "NADA a ≤ %.1f m nessa altura" % max(raio, 3.0)))
saida.append(f"\nÓRFÃS (sem nenhum objeto com escada/degrau no nome no lugar do lance): {len(orfas)} de {len(ESC)}: {orfas}")
saida.append("Atenção: é pelo NOME e pela posição dos objetos (YAML); escada que virou parte de outra malha (ex. casa LP juntada) aparece como "
             "'sem objeto de escada' com a casa entre os mais perto — confirmar essas no Unity.")
open(os.path.join(AQUI, "escadas_orfas.txt"), "w", encoding="utf-8").write("\n".join(saida) + "\n")
print("\n".join(saida[-3:]))
