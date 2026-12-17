# Leitor da cena Unity em YAML (só leitura): GameObjects, Transforms, MeshFilters,
# MeshRenderers e PrefabInstances. Grava cache em cena_cache.pkl.
import re, pickle, os, sys
CENA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
CACHE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cena_cache.pkl")

rx_head = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?", re.M)
rx_ref = re.compile(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]+), type: (\d+))?\}")
def v3(s):
    return tuple(float(x) for x in re.findall(r"[xyz]: (-?[\d.eE+-]+)", s)[:3])
def q4(s):
    d = dict(re.findall(r"([xyzw]): (-?[\d.eE+-]+)", s))
    return (float(d["x"]), float(d["y"]), float(d["z"]), float(d["w"]))

def ler():
    if os.path.exists(CACHE) and os.path.getmtime(CACHE) > os.path.getmtime(CENA):
        return pickle.load(open(CACHE, "rb"))
    txt = open(CENA, encoding="utf-8", errors="replace").read()
    heads = list(rx_head.finditer(txt))
    go, tr, mf, mr, pi = {}, {}, {}, {}, {}
    for i, h in enumerate(heads):
        tipo = int(h.group(1)); fid = int(h.group(2)); stripped = bool(h.group(3))
        corpo = txt[h.end(): heads[i+1].start() if i+1 < len(heads) else len(txt)]
        def campo(nome):
            m = re.search(r"^  " + nome + r": ?(.*)$", corpo, re.M)
            return m.group(1) if m else None
        if tipo == 1:
            go[fid] = dict(nome=(campo("m_Name") or "").strip(), ativo=(campo("m_IsActive") or "1").strip() == "1",
                           pi=int(rx_ref.search(campo("m_PrefabInstance") or "{fileID: 0}").group(1)), stripped=stripped,
                           linha=txt.count("\n", 0, h.start()) + 1 if False else None)
        elif tipo == 4:
            if stripped:
                tr[fid] = dict(stripped=True, pi=int(rx_ref.search(campo("m_PrefabInstance")).group(1)))
                continue
            tr[fid] = dict(go=int(rx_ref.search(campo("m_GameObject")).group(1)),
                           pos=v3(campo("m_LocalPosition")), rot=q4(campo("m_LocalRotation")),
                           esc=v3(campo("m_LocalScale")), pai=int(rx_ref.search(campo("m_Father")).group(1)),
                           pi=int(rx_ref.search(campo("m_PrefabInstance") or "{fileID: 0}").group(1)))
        elif tipo == 33 and not stripped:
            m = rx_ref.search(campo("m_Mesh"))
            mf[fid] = dict(go=int(rx_ref.search(campo("m_GameObject")).group(1)),
                           mesh=(int(m.group(1)), m.group(2), m.group(3)))
        elif tipo == 23 and not stripped:
            mats = rx_ref.findall(corpo.split("m_Materials:")[1].split("m_StaticBatchInfo")[0]) if "m_Materials:" in corpo else []
            mr[fid] = dict(go=int(rx_ref.search(campo("m_GameObject")).group(1)),
                           on=(campo("m_Enabled") or "1").strip() == "1", mats=mats)
        elif tipo == 1001:
            src = rx_ref.search(campo("m_SourcePrefab"))
            pai = re.search(r"m_TransformParent: \{fileID: (-?\d+)", corpo)
            mods = re.findall(r"- target: \{fileID: (-?\d+), guid: ([0-9a-f]+), type: \d+\}\s*\n\s*propertyPath: (.*)\n\s*value: (.*)\n", corpo)
            pi[fid] = dict(src=src.group(2) if src else None, pai=int(pai.group(1)) if pai else 0, mods=mods)
    dados = dict(go=go, tr=tr, mf=mf, mr=mr, pi=pi)
    pickle.dump(dados, open(CACHE, "wb"))
    return dados

if __name__ == "__main__":
    d = ler()
    print({k: len(v) for k, v in d.items()})
