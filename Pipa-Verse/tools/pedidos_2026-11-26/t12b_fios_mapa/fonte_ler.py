# T12b: leitor da cena fonte ReeloCity.unity (GameObject, Transform, MeshFilter, MeshRenderer) — sem Unity.
import re, numpy as np
F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
def q2m(x, y, z, w):
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def v3(s): return [float(a) for a in re.findall(r"[xyzw]: (-?[\d.eE+-]+)", s)]
def ler():
    cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
    parts = cab.split(open(F, encoding="utf-8", errors="replace").read())
    gos, trs, mfs, mrs = {}, {}, {}, {}
    for k in range(1, len(parts), 4):
        tp, i, strip, b = parts[k], parts[k + 1], parts[k + 2], parts[k + 3]
        if strip: continue
        if tp == "1": m = re.search(r"m_Name: (.*)", b); gos[i] = m.group(1).strip() if m else ""
        elif tp == "4":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); fa = re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1)
            M = np.eye(4); M[:3, :3] = q2m(*v3(re.search(r"m_LocalRotation: \{.*\}", b).group(0))) * np.array(v3(re.search(r"m_LocalScale: \{.*\}", b).group(0)))
            M[:3, 3] = v3(re.search(r"m_LocalPosition: \{.*\}", b).group(0)); trs[i] = (g, fa, M)
        elif tp == "33":
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); m = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", b)
            if m: mfs[g] = (m.group(1), m.group(2))
    g2t = {v[0]: k for k, v in trs.items()}; cache = {}
    def mundo(ti):
        if ti in cache: return cache[ti]
        g, fa, M = trs[ti]; W = M if fa not in trs else mundo(fa) @ M; cache[ti] = W; return W
    def caminho(ti):
        n = []
        while ti in trs: n.append(gos.get(trs[ti][0], "?")); ti = trs[ti][1]
        return "/".join(n[::-1])
    return gos, trs, mfs, g2t, mundo, caminho
