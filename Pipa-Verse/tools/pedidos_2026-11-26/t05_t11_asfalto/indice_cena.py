# -*- coding: utf-8 -*-
"""T05/T11 - indice da cena ReeloCity.unity (so leitura, fora do Unity).

Gera indice.json no scratch/argumento com: GameObjects, Transforms, MeshFilters,
MeshRenderers (materiais por guid), PrefabInstances com override de material.
Uso: python indice_cena.py CENA.unity SAIDA.json
"""
import json, re, sys, os

ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"

def guid_map():
    m = {}
    for raiz, _, arqs in os.walk(ASSETS):
        for a in arqs:
            if not a.endswith(".meta"):
                continue
            p = os.path.join(raiz, a)
            try:
                with open(p, encoding="utf-8", errors="ignore") as f:
                    for ln in f:
                        if ln.startswith("guid:"):
                            m[ln.split()[1]] = os.path.relpath(p[:-5], ASSETS)
                            break
            except OSError:
                pass
    return m

RX_HDR = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?", re.M)
RX_REF = re.compile(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: \d+)?\}")

def main(cena, saida):
    with open(cena, encoding="utf-8", errors="ignore") as f:
        txt = f.read()
    hdrs = list(RX_HDR.finditer(txt))
    go, tr, mf, mr, pi = {}, {}, {}, {}, {}
    for i, h in enumerate(hdrs):
        cls, fid = int(h.group(1)), h.group(2)
        corpo = txt[h.end(): hdrs[i + 1].start() if i + 1 < len(hdrs) else len(txt)]
        def campo(nome):
            m = re.search(r"^\s*" + nome + r": (.*)$", corpo, re.M)
            return m.group(1).strip() if m else None
        def ref(nome):
            v = campo(nome)
            if not v:
                return None
            m = RX_REF.search(v)
            return (m.group(1), m.group(2)) if m else None
        if cls == 1:
            go[fid] = {"nome": campo("m_Name"), "ativo": campo("m_IsActive"),
                       "pi": (ref("m_PrefabInstance") or ("0",))[0]}
        elif cls in (4, 224):
            pos = re.search(r"m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", corpo)
            rot = re.search(r"m_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}", corpo)
            esc = re.search(r"m_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", corpo)
            tr[fid] = {"go": (ref("m_GameObject") or ("0",))[0],
                       "pai": (ref("m_Father") or ("0",))[0],
                       "pos": [float(x) for x in pos.groups()] if pos else None,
                       "rot": [float(x) for x in rot.groups()] if rot else None,
                       "esc": [float(x) for x in esc.groups()] if esc else None}
        elif cls == 33:
            mf[fid] = {"go": (ref("m_GameObject") or ("0",))[0], "mesh": ref("m_Mesh")}
        elif cls == 23:
            mats = []
            mm = re.search(r"m_Materials:\n((?:\s*- \{[^\n]*\n)*)", corpo)
            if mm:
                for r in RX_REF.finditer(mm.group(1)):
                    mats.append(r.group(2))
            mr[fid] = {"go": (ref("m_GameObject") or ("0",))[0],
                       "ativo": campo("m_Enabled"), "mats": mats,
                       "lm": campo("m_LightmapIndex"),
                       "sortingOrder": campo("m_SortingOrder")}
        elif cls == 1001:
            fonte = ref("m_SourcePrefab")
            mods = re.findall(r"propertyPath: (m_Materials\.Array\.data\[\d+\])\n\s*value: ?\n\s*objectReference: \{fileID: (-?\d+), guid: ([0-9a-f]{32})", corpo)
            pi[fid] = {"fonte": fonte[1] if fonte else None, "mats": mods}
    json.dump({"go": go, "tr": tr, "mf": mf, "mr": mr, "pi": pi, "guids": guid_map()},
              open(saida, "w", encoding="utf-8"))
    print("GO", len(go), "TR", len(tr), "MF", len(mf), "MR", len(mr), "PI", len(pi))

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
