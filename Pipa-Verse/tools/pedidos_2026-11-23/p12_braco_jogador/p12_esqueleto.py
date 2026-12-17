# P12 (25/11/2026) - le o prefab do esqueleto padrao do avatar (YAML do Unity) FORA do Unity:
# nome, pai, posicao/rotacao locais e de mundo (repouso) de cada osso. So leitura.
import re, io, numpy as np

PREFAB = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab"

def qmat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def ler(prefab=PREFAB):
    txt = io.open(prefab, encoding="utf-8").read()
    docs = re.split(r"\n--- !u!(\d+) &(-?\d+)[^\n]*\n", "\n" + txt)
    go = {}; tr = {}
    for k in range(1, len(docs), 3):
        tipo, fid, corpo = docs[k], docs[k + 1], docs[k + 2]
        if tipo == "1":
            go[fid] = re.search(r"m_Name: (.*)", corpo).group(1).strip()
        elif tipo == "4":
            f = lambda n: [float(v) for v in re.search(n + r": \{x: (\S+), y: (\S+), z: (\S+?)(?:, w: (\S+))?\}", corpo).groups() if v is not None]
            tr[fid] = dict(go=re.search(r"m_GameObject: \{fileID: (-?\d+)\}", corpo).group(1),
                           pai=re.search(r"m_Father: \{fileID: (-?\d+)\}", corpo).group(1),
                           p=np.array(f("m_LocalPosition")), q=np.array(f("m_LocalRotation")), s=np.array(f("m_LocalScale")))
    ossos = {}
    def mundo(fid):
        t = tr[fid]
        if "M" in t: return t["M"]
        L = np.eye(4); L[:3, :3] = qmat(t["q"]) * t["s"][None, :]; L[:3, 3] = t["p"]
        t["M"] = (mundo(t["pai"]) @ L) if t["pai"] in tr else L
        return t["M"]
    for fid, t in tr.items():
        nome = go.get(t["go"], "?"); M = mundo(fid)
        ossos[nome] = dict(pai=go.get(tr[t["pai"]]["go"]) if t["pai"] in tr else None, pos=M[:3, 3].copy(), M=M.copy(), local=t["p"].copy())
    return ossos

if __name__ == "__main__":
    import sys
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
    o = ler(); print(len(o), "ossos")
    for n in ("Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "LeftArm", "LeftArmTwist1", "LeftArmTwist1Bind", "LeftArmTwist2Bind", "LeftArmTwist3Bind",
              "LeftForeArm", "LeftForeArmTwist1Bind", "LeftForeArmTwist3Bind", "LeftHand", "LeftHandBind", "RightArm", "RightForeArm", "RightHand", "Spine1Bind", "Spine2Bind", "HipsBind", "LeftShoulderBind"):
        if n in o: print(f"{n:24s} pai={str(o[n]['pai']):16s} pos={np.round(o[n]['pos'], 4)} escala_det={np.linalg.det(o[n]['M'][:3,:3]):.3f}")
        else: print(n, "NAO EXISTE")
