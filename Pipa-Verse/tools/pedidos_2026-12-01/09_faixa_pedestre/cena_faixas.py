# Item 9 (01/12) — SÓ LEITURA da cena do disco (texto YAML). Acha os objetos que desenham faixa de pedestre
# (malhas por guid), com nome, caminho, ativo, renderer ligado e transform de mundo.
import re, sys, os, json, numpy as np

CENA = sys.argv[1] if len(sys.argv) > 1 else r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
GUIDS = {
    "bd73edaf64c28aa4b8d6c39611d64704": "R1_MalhaViaria_Sinalizacao_branca",
    "87643a2d1080fe2418aee2023e77fc63": "Bairro_Arena_Mobiliario_Faixas_pedestre",
    "4fea52974e221d54892a75eee5141fab": "Bairro_Centro_Faixas_pedestre_001",
    "0f284d5ac7b42824db2a29ea6876b9ea": "Bairro_Parque_Faixas_pedestres",
    "80eb85c2ee6dbe94c902200308f9181c": "Bairro_Praca_Sinalizacao_horizontal",
    "24c8c34d255bba74e8d211c11a16db3f": "Bairro_LajeNova_Sinalizacao",
}
GO = {}; TR = {}; COMP = {}   # COMP: fileID -> (tipo, go, extra)
cur = None; tipo = None; buf = []
def fecha():
    if cur is None: return
    t = "".join(buf)
    if tipo == "1":
        nm = re.search(r"m_Name: (.*)", t); at = re.search(r"m_IsActive: (\d)", t)
        GO[cur] = {"nome": nm.group(1).strip() if nm else "?", "ativo": at.group(1) == "1" if at else True}
    elif tipo in ("4", "224"):
        g = re.search(r"m_GameObject: \{fileID: (\d+)\}", t); f = re.search(r"m_Father: \{fileID: (\d+)\}", t)
        def v(k, n):
            m = re.search(k + r": \{(.*?)\}", t)
            if not m: return None
            d = dict(re.findall(r"(\w): ([-\d.eE]+)", m.group(1)))
            return [float(d.get(c, 0)) for c in "xyzw"[:n]]
        if g: TR[cur] = {"go": g.group(1), "pai": f.group(1) if f else "0", "p": v("m_LocalPosition", 3), "r": v("m_LocalRotation", 4), "s": v("m_LocalScale", 3)}
    elif tipo in ("33", "23", "64"):
        g = re.search(r"m_GameObject: \{fileID: (\d+)\}", t)
        mesh = re.search(r"m_Mesh: \{fileID: \d+, guid: ([0-9a-f]+)", t)
        en = re.search(r"m_Enabled: (\d)", t)
        if g: COMP[cur] = (tipo, g.group(1), mesh.group(1) if mesh else None, en.group(1) == "1" if en else True)
with open(CENA, encoding="utf-8", errors="replace") as fh:
    for ln in fh:
        if ln.startswith("--- !u!"):
            fecha()
            m = re.match(r"--- !u!(\d+) &(-?\d+)", ln); tipo, cur = m.group(1), m.group(2); buf = []
            if "stripped" in ln: tipo = "x"
        elif tipo in ("1", "4", "224", "33", "23", "64"):
            buf.append(ln)
    fecha()
go2tr = {t["go"]: k for k, t in TR.items()}
go2mr = {c[1]: c for c in COMP.values() if c[0] == "23"}
def qrot(q, v):
    x, y, z, w = q; u = np.array([x, y, z]); v = np.array(v)
    return 2*np.dot(u, v)*u + (w*w - np.dot(u, u))*v + 2*w*np.cross(u, v)
def qmul(a, b):
    x1,y1,z1,w1 = a; x2,y2,z2,w2 = b
    return (w1*x2+x1*w2+y1*z2-z1*y2, w1*y2-x1*z2+y1*w2+z1*x2, w1*z2+x1*y2-y1*x2+z1*w2, w1*w2-x1*x2-y1*y2-z1*z2)
def mundo(tid):
    t = TR.get(tid)
    if t is None: return (np.zeros(3), (0,0,0,1), np.ones(3), True, [])
    p, r, s = np.array(t["p"] or [0,0,0]), tuple(t["r"] or [0,0,0,1]), np.array(t["s"] or [1,1,1])
    g = GO.get(t["go"], {"nome": "?", "ativo": True})
    if t["pai"] != "0":
        P, R, S, A, cam = mundo(t["pai"])
        return (P + qrot(R, S * p), qmul(R, r), S * s, A and g["ativo"], cam + [g["nome"]])
    return (p, r, s, g["ativo"], [g["nome"]])
saida = []
for k, c in COMP.items():
    if c[0] != "33" or c[2] not in GUIDS: continue
    tr = go2tr.get(c[1]); P, R, S, A, cam = mundo(tr)
    mr = go2mr.get(c[1])
    saida.append({"malha": GUIDS[c[2]], "caminho": "/".join(cam), "ativo_na_hierarquia": A, "renderer_ligado": mr[3] if mr else None,
                  "pos": [round(float(x), 3) for x in P], "rot": [round(float(x), 5) for x in R], "esc": [round(float(x), 4) for x in S]})
for s in saida: print(json.dumps(s, ensure_ascii=False))
json.dump(saida, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "cena_faixas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
