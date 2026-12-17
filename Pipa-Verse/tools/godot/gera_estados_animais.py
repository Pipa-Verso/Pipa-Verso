# Gera res://animacoes_genericas/estados.json: por prefab de bicho, os estados do AnimatorController do Unity
# (nome -> clipe, speed, transicoes automaticas por exitTime) e o estado padrao.
import os, re, json, glob, sys
U = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
SAIDA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Godot/animacoes_genericas/estados.json"
guid_path = {}
for raiz in ["PipaVerse/Animacoes", "PipaVerse/Animais", "Bublisher"]:
    for m in glob.glob(os.path.join(U, raiz, "**", "*.meta"), recursive=True):
        with open(m, encoding="utf-8", errors="ignore") as f:
            for l in f:
                if l.startswith("guid:"):
                    guid_path[l.split()[1]] = m[:-5]; break

def docs(path):
    txt = open(path, encoding="utf-8", errors="ignore").read()
    r = {}
    for blk in re.split(r"^--- ", txt, flags=re.M)[1:]:
        h = re.match(r"!u!(\d+) &(-?\d+)", blk)
        if h: r[h.group(2)] = (h.group(1), blk)
    return r

_fbx = {}
def nome_clipe(fid, guid, tipo):
    p = guid_path.get(guid)
    if p is None: return None
    if tipo == "2":
        m = re.search(r"m_Name: (.*)", open(p, encoding="utf-8", errors="ignore").read())
        return m.group(1).strip()
    if p not in _fbx:
        t = open(p + ".meta", encoding="utf-8", errors="ignore").read()
        d = {}; cur = None
        for l in t.splitlines():
            mn = re.match(r"^\s+(?:- )?name: (.*)$", l)
            if mn: cur = mn.group(1).strip(); continue
            mi = re.match(r"^\s+internalID: (-?\d+)", l)
            if mi and cur is not None: d[mi.group(1)] = cur; cur = None
        _fbx[p] = d
    return _fbx[p].get(fid)

def campo(blk, n):
    m = re.search(r"\n\s*" + n + r": (.*)", blk); return m.group(1).strip() if m else None

res = {}
for pf in glob.glob(os.path.join(U, "PipaVerse/Resources/Animais/**/*.prefab"), recursive=True):
    t = open(pf, encoding="utf-8", errors="ignore").read()
    m = re.search(r"propertyPath: m_Controller\s*\n\s*value:.*\n\s*objectReference: \{fileID: 9100000, guid: (\w+)", t)
    if not m:
        m = re.search(r"m_Controller: \{fileID: 9100000, guid: (\w+)", t)
    if not m: print("sem controller", pf); continue
    ctl = guid_path[m.group(1)]
    D = docs(ctl)
    estados = {}; padrao = None
    for fid, (tipo, blk) in D.items():
        if tipo == "1107":
            pm = re.search(r"m_DefaultState: \{fileID: (-?\d+)\}", blk)
            padrao = campo(D[pm.group(1)][1], "m_Name")
    for fid, (tipo, blk) in D.items():
        if tipo != "1102": continue
        mo = re.search(r"m_Motion: \{fileID: (-?\d+), guid: (\w+), type: (\d)\}", blk)
        clipe = nome_clipe(*mo.groups()) if mo else None
        trans = []
        tm = re.search(r"m_Transitions:\s*\n((?:\s*- \{fileID: -?\d+\}\n)*)", blk)
        if tm:
            for tid in re.findall(r"fileID: (-?\d+)", tm.group(1)):
                tb = D[tid][1]
                dst = re.search(r"m_DstState: \{fileID: (-?\d+)\}", tb).group(1)
                trans.append({"destino": campo(D[dst][1], "m_Name"), "exit_time": float(campo(tb, "m_ExitTime")),
                              "tem_exit_time": campo(tb, "m_HasExitTime") == "1", "duracao": float(campo(tb, "m_TransitionDuration")),
                              "fixa": campo(tb, "m_HasFixedDuration") == "1", "condicoes": "m_Conditions: []" not in tb})
        estados[campo(blk, "m_Name")] = {"clipe": clipe, "speed": float(campo(blk, "m_Speed")), "transicoes": trans}
    nome = os.path.splitext(os.path.basename(pf))[0]
    res[nome] = {"controller": os.path.basename(ctl), "padrao": padrao, "estados": estados}
os.makedirs(os.path.dirname(SAIDA), exist_ok=True)
json.dump(res, open(SAIDA, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
for k,v in res.items():
    print(k, v["controller"], v["padrao"])
    for e,x in v["estados"].items(): print("   ", e, x["clipe"], x["speed"], [(t["destino"], t["exit_time"], t["duracao"], t["tem_exit_time"], t["condicoes"]) for t in x["transicoes"]])
