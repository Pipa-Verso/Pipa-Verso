# L02: utilitários sobre cena11.pkl (mundo, caminho, ativo) + nós dos .glb de prefab
import pickle, re, os, json, struct, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
C = pickle.load(open(os.path.join(AQUI, "cena11.pkl"), "rb")); gos, trs, pis, strip_tr, mf = C["gos"], C["trs"], C["pis"], C["strip_tr"], C["mf"]
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/"
def q2m(x, y, z, w):
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def mat(p, r, s):
    M = np.eye(4); M[:3, :3] = q2m(*r) * np.array(s); M[:3, 3] = p; return M
cache = {}
def mundo(ti):
    if ti in cache: return cache[ti]
    if ti in trs:
        g, fa, p, r, s = trs[ti]; M = mat(p, r, s)
    elif ti in strip_tr:                      # transform raiz de prefab: mundo do pai do prefab x local (mods)
        pi = pis[strip_tr[ti]]; M = raiz_prefab(pi); fa = pi["pai"]
    else: return np.eye(4)
    W = M if fa in ("0",) else mundo(fa) @ M; cache[ti] = W; return W
def raiz_prefab(pi):
    d = {}
    for t, pp, v in pi["mods"]:
        if pp.startswith(("m_LocalPosition.", "m_LocalRotation.", "m_LocalScale.")): d.setdefault(t, {})[pp] = float(v)
    # o alvo da raiz é o transform com mais campos de posição
    if not d: return np.eye(4)
    t = max(d, key=lambda k: len(d[k])); x = d[t]
    p = [x.get("m_LocalPosition." + a, 0) for a in "xyz"]; r = [x.get("m_LocalRotation." + a, 1 if a == "w" else 0) for a in "xyzw"]
    s = [x.get("m_LocalScale." + a, 1) for a in "xyz"]; return mat(p, r, s)
def nome_go(ti):
    if ti in trs: return gos.get(trs[ti][0], ("?",))[0]
    if ti in strip_tr:
        pi = pis[strip_tr[ti]]
        for t, pp, v in pi["mods"]:
            if pp == "m_Name": return v.strip()
        return "<prefab " + str(pi["guid"]) + ">"
    return "?"
def pai(ti):
    if ti in trs: return trs[ti][1]
    if ti in strip_tr: return pis[strip_tr[ti]]["pai"]
    return "0"
def caminho(ti):
    n = []
    while ti not in ("0", None) and (ti in trs or ti in strip_tr): n.append(nome_go(ti)); ti = pai(ti)
    return "/".join(n[::-1])
def ativo(ti):
    while ti in trs or ti in strip_tr:
        if ti in trs and not gos.get(trs[ti][0], ("", True))[1]: return False
        if ti in strip_tr:
            for t, pp, v in pis[strip_tr[ti]]["mods"]:
                if pp == "m_IsActive" and v.strip() == "0": return False
        ti = pai(ti)
    return True
def glb(f):
    b = open(f, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; return json.loads(b[20:20 + n])
def guid_de(f):
    return re.search(r"guid: (\w+)", open(f + ".meta", encoding="utf-8").read()).group(1)
