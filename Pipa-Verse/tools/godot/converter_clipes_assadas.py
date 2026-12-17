"""Converte os clipes genéricos "Assadas" (Assets/PipaVerse/Animacoes/Assadas/<modelo>/<nome>.anim, YAML do Unity, gerados pelo
Editor/AssarAnimacoesHumanoides.cs) para PipaVerse-Godot/animacoes_json/<guid>_7400000.json — o mesmo formato dos clipes de
modelo já exportados ({nome, origem, duracao, fps, loop, ossos, quadros}), amostrados a 30 qps com a interpolação de Hermite
do Unity (inSlope/outSlope; tangente infinita = degrau). Espaço do Godot: posição (−x, y, z), rotação (x, −y, −z, w).
Ossos sem curva de posição (ou de rotação) ficam com o valor do 1º quadro de um clipe já exportado do MESMO modelo
(pose de repouso daquele osso). Só LÊ o projeto Unity."""
import os, re, json, glob, math
import yaml

R = r"D:\Pipa Verse\Pipa-Verse"
ASSADAS = os.path.join(R, "PipaVerse-Unity63", "Assets", "PipaVerse", "Animacoes", "Assadas")
SAIDA = os.path.join(R, "PipaVerse-Godot", "animacoes_json")
FPS = 30


def carregar_yaml(arq):
    t = open(arq, encoding="utf-8").read()
    t = re.sub(r"^--- !u!\d+ &-?\d+.*$", "---", t, flags=re.M)
    t = re.sub(r"^%TAG.*$|^%YAML.*$", "", t, flags=re.M)
    docs = [d for d in yaml.safe_load_all(t) if d]
    return docs[0]["AnimationClip"]


def hermite(keys, t, comp):
    if not keys:
        return None
    if t <= keys[0]["time"]:
        return float(keys[0]["value"][comp] if comp else keys[0]["value"])
    if t >= keys[-1]["time"]:
        return float(keys[-1]["value"][comp] if comp else keys[-1]["value"])
    for a, b in zip(keys, keys[1:]):
        if a["time"] <= t <= b["time"]:
            v0 = float(a["value"][comp] if comp else a["value"]); v1 = float(b["value"][comp] if comp else b["value"])
            s0 = a["outSlope"][comp] if comp else a["outSlope"]; s1 = b["inSlope"][comp] if comp else b["inSlope"]
            dt = b["time"] - a["time"]
            if dt <= 0:
                return v1
            if isinstance(s0, str) or isinstance(s1, str) or (isinstance(s0, float) and math.isinf(s0)) or (isinstance(s1, float) and math.isinf(s1)):
                return v0   # tangente infinita: degrau
            u = (t - a["time"]) / dt
            u2, u3 = u * u, u * u * u
            return (2 * u3 - 3 * u2 + 1) * v0 + (u3 - 2 * u2 + u) * float(s0) * dt + (-2 * u3 + 3 * u2) * v1 + (u3 - u2) * float(s1) * dt
    return float(keys[-1]["value"][comp] if comp else keys[-1]["value"])


def repouso_do_modelo(modelo):
    """1º quadro de um clipe já exportado do mesmo modelo: {osso: [px,py,pz,qx,qy,qz,qw]} (espaço do Godot)."""
    for f in glob.glob(os.path.join(SAIDA, "*.json")):
        try:
            d = json.load(open(f, encoding="utf-8"))
        except Exception:
            continue
        if "/%s/" % modelo in d.get("origem", "").replace("\\", "/") and d.get("quadros"):
            q0 = d["quadros"][0]
            return {o: q0[i * 7:i * 7 + 7] for i, o in enumerate(d["ossos"])}
    return {}


def converter(arq, modelo):
    guid = re.search(r"guid: (\w+)", open(arq + ".meta", encoding="utf-8").read()).group(1)
    c = carregar_yaml(arq)
    dur = float(c["m_AnimationClipSettings"]["m_StopTime"]) - float(c["m_AnimationClipSettings"]["m_StartTime"])
    loop = int(c["m_AnimationClipSettings"].get("m_LoopTime", 0)) == 1
    rot = {x["path"]: x["curve"]["m_Curve"] for x in (c.get("m_RotationCurves") or [])}
    pos = {x["path"]: x["curve"]["m_Curve"] for x in (c.get("m_PositionCurves") or [])}
    caminhos = sorted(set(rot) | set(pos), key=lambda p: (p.count("/"), p))
    rep = repouso_do_modelo(modelo)
    ossos = [p.split("/")[-1] if p else modelo for p in caminhos]
    n = max(1, int(round(dur * FPS)) + 1)
    quadros = []
    for k in range(n):
        t = min(dur, k / FPS)
        linha = []
        for p, o in zip(caminhos, ossos):
            base = rep.get(o, [0, 0, 0, 0, 0, 0, 1])
            if p in pos:
                x, y, z = (hermite(pos[p], t, a) for a in "xyz")
                linha += [-x, y, z]
            else:
                linha += list(base[0:3])
            if p in rot:
                qx, qy, qz, qw = (hermite(rot[p], t, a) for a in "xyzw")
                m = math.sqrt(qx * qx + qy * qy + qz * qz + qw * qw) or 1.0
                linha += [qx / m, -qy / m, -qz / m, qw / m]
            else:
                linha += list(base[3:7])
        quadros.append([round(v, 6) for v in linha])
    out = {"nome": os.path.basename(arq)[:-5], "origem": arq.replace(R + os.sep, "").replace("\\", "/"),
           "duracao": dur, "fps": FPS, "loop": loop, "ossos": ossos, "quadros": quadros}
    json.dump(out, open(os.path.join(SAIDA, guid + "_7400000.json"), "w", encoding="utf-8"), separators=(",", ":"))
    return len(ossos), n, bool(rep)


tot = 0
sem_rep = set()
for modelo in sorted(os.listdir(ASSADAS)):
    pasta = os.path.join(ASSADAS, modelo)
    if not os.path.isdir(pasta):
        continue
    for a in sorted(glob.glob(os.path.join(pasta, "*.anim"))):
        no, nq, tem = converter(a, modelo)
        tot += 1
        if not tem:
            sem_rep.add(modelo)
print("clipes convertidos:", tot, "| modelos sem clipe de referência (repouso):", sorted(sem_rep))
