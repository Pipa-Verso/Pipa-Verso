# 25/11/2026 (JOGADOR-BIO): roda a PRÓPRIA classe Biomecanica (tools/animacao/biomecanica.py, sem alterar) sobre os quadros gravados
# em Play por tools/ue/rs/jb_medir.cs. A classe pede bpy/mathutils; aqui entram dublês mínimos (Vector/Matrix com numpy) e um
# "esqueleto" cujos ossos são lidos do CSV. Unity é canhoto: x é espelhado (posição x -> -x; quatérnio (x,y,z,w) -> (x,-y,-z,w)),
# que é a mesma conversão Unity -> Blender.
# Uso: python -I jb_analisar.py <medidas/jb_TAG.csv> [<saida.txt>]   (sem saída: imprime)
import sys, types, math, csv, collections
import numpy as np


class Vector:
    def __init__(self, v): self.v = np.array(v, dtype=float)
    def __sub__(self, o): return Vector(self.v - o.v)
    def __add__(self, o): return Vector(self.v + o.v)
    def __neg__(self): return Vector(-self.v)
    def __mul__(self, k): return Vector(self.v * float(k))
    __rmul__ = __mul__
    def dot(self, o): return float(self.v @ o.v)
    def cross(self, o): return Vector(np.cross(self.v, o.v))
    @property
    def length(self): return float(np.linalg.norm(self.v))
    def normalized(self):
        n = np.linalg.norm(self.v); return Vector(self.v / n if n > 0 else self.v)
    def normalize(self):
        n = np.linalg.norm(self.v)
        if n > 0: self.v = self.v / n
    def copy(self): return Vector(self.v.copy())
    def angle(self, o):
        a, b = np.linalg.norm(self.v), np.linalg.norm(o.v)
        return math.acos(max(-1.0, min(1.0, float(self.v @ o.v) / (a * b)))) if a > 0 and b > 0 else 0.0


class Matrix:
    def __init__(self, m): self.m = np.array(m, dtype=float)
    def __matmul__(self, o):
        if isinstance(o, Vector): return Vector(self.m @ o.v)
        return Matrix(self.m @ o.m)
    def to_3x3(self): return Matrix(self.m[:3, :3])
    def normalized(self): return self
    def inverted(self): return Matrix(np.linalg.inv(self.m))


m_bpy = types.ModuleType("bpy"); m_mu = types.ModuleType("mathutils"); m_mu.Vector = Vector; m_mu.Matrix = Matrix
sys.modules["bpy"] = m_bpy; sys.modules["mathutils"] = m_mu
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py"
ns = {}; exec(compile(open(FONTE, encoding="utf-8").read(), FONTE, "exec"), ns)
Biomecanica, LIMITES = ns["Biomecanica"], ns["LIMITES"]

OSSOS = ["Hips", "Spine2", "Neck", "Head", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
         "RightArm", "RightForeArm", "RightHand", "RightHandMiddle1", "LeftArm", "LeftForeArm", "LeftHand", "LeftHandMiddle1"]


def rot(x, y, z, w):
    y, z = -y, -z   # espelho em x
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


class Osso:
    def __init__(self, nome): self.name = nome; self.head = Vector([0, 0, 0]); self.matrix = Matrix(np.eye(3))


class Ossos:
    def __init__(self): self.d = {n: Osso(n) for n in OSSOS}
    def __getitem__(self, k): return self.d[k]
    def __iter__(self): return iter(self.d.values())


class Esqueleto:
    def __init__(self):
        self.matrix_world = Matrix(np.eye(3)); self.pose = types.SimpleNamespace(bones=Ossos())
    def por(self, linha):
        for n in OSSOS:
            v = [float(linha[f"{n}_{s}"]) for s in ("px", "py", "pz", "qx", "qy", "qz", "qw")]
            if any(math.isnan(x) for x in v): return False
            o = self.pose.bones[n]; o.head = Vector([-v[0], v[1], v[2]]); o.matrix = Matrix(rot(*v[3:]))
        return True


def base(k): return k.split("_", 1)[1] if k.startswith(("Right_", "Left_")) else k


def main():
    arq = sys.argv[1]; saida = sys.argv[2] if len(sys.argv) > 2 else None
    linhas = list(csv.DictReader(open(arq, encoding="utf-8"), delimiter=";"))
    esq = Esqueleto(); bio = None; bios = {}
    # por grupo: quadros, medidas, min/max de cada junta, fora de cada junta
    G = collections.OrderedDict()
    def grupo(nome): return G.setdefault(nome, {"q": 0, "m": 0, "mm": {}, "fora": {}, "qfora": 0, "tem": set(), "anim": collections.Counter(), "pose": collections.Counter(), "acao": collections.Counter(), "vel": []})
    total_q = total_m = total_f = 0; pes = collections.defaultdict(list)
    for L in linhas:
        if L["fase"].startswith("REST"):   # repouso do Avatar (um por corpo): nova instância da classe
            e2 = Esqueleto()
            if e2.por(L): bios[L["fase"][5:]] = (e2, Biomecanica(e2))
            continue
        chave = L["fase"][4:] if L["fase"].startswith("npc:") else ""
        if chave not in bios: continue
        esq, bio = bios[chave]
        if not esq.por(L): continue
        med = bio.medir(); fora = bio.fora(med); total_q += 1; total_m += len(med); total_f += len(fora)
        fase = L["fase"]; tr = fase.startswith("trans:")
        nomes = ["FASE " + fase] if not tr else ["TRANSIÇÃO " + fase[6:]]
        if fase.startswith("npc:"): nomes = ["FASE NPC " + fase[4:]]
        nomes.append("CLIPE " + L["anim"] + ("+limite" if fase.endswith("+limite") else "") + (" [transições]" if tr else ""))
        for nm in nomes:
            g = grupo(nm); g["q"] += 1; g["m"] += len(med); g["tem"].add(L["tem_andar_novo"]); g["anim"][L["anim"]] += 1
            g["pose"][f'{L["pose_clipe"]}'] += 1; g["acao"][L["acao_pipa"] + "/" + L["estado_pipa"]] += 1; g["vel"].append(float(L["vel"]))
            if fora: g["qfora"] += 1
            for k, v in med.items():
                a = g["mm"].get(k); g["mm"][k] = (v, v) if a is None else (min(a[0], v), max(a[1], v))
            for k, v, lim in fora: g["fora"].setdefault(k, []).append(v)
        if not tr: pes[fase].append(min(float(L[c]) - float(L["raiz_y"]) for c in ("RightFoot_y", "RightToeBase_y", "LeftFoot_y", "LeftToeBase_y")))
    out = [f"BIOMECÂNICA DO JOGADOR AO VIVO (Play) — classe Biomecanica de tools/animacao/biomecanica.py (sem alterar, folga 0,5°) sobre {arq}",
           f"pose medida: a final do quadro (depois de Animator, IK, pose calculada e todos os LateUpdate), avatar visível",
           f"TOTAL: quadros {total_q}; medidas junta×quadro {total_m}; FORA {total_f}", ""]
    for nm, g in G.items():
        nf = sum(len(v) for v in g["fora"].values())
        out.append(f"== {nm}: quadros {g['q']}; medidas {g['m']}; fora {nf} (em {g['qfora']} quadros); TemAndarNovo={'/'.join(sorted(g['tem']))}; "
                   f"clipe tocando: {', '.join(f'{k}×{v}' for k, v in g['anim'].most_common())}; pose calculada: {', '.join(f'{k}×{v}' for k, v in g['pose'].most_common())}; "
                   f"pipa: {', '.join(f'{k}×{v}' for k, v in g['acao'].most_common())}; velocidade {min(g['vel']):.2f}…{max(g['vel']):.2f} m/s")
        for k in sorted(g["fora"]):
            v = g["fora"][k]; lo, hi = LIMITES[base(k)]; out.append(f"   FORA {k}: {len(v)} quadros, {min(v):+.1f}…{max(v):+.1f}° (limite {lo}…{hi})")
        if nm.startswith("FASE"):
            out.append("   mín…máx de cada junta: " + "; ".join(f"{k} {a:+.1f}…{b:+.1f}" for k, (a, b) in sorted(g["mm"].items())))
    out.append(""); out.append("ponto mais baixo dos ossos do pé (tornozelo/dedos) acima da raiz, por fase (m): " + "; ".join(f"{k} {min(v):+.3f}…{max(v):+.3f}" for k, v in pes.items()))
    txt = "\n".join(out) + "\n"
    if saida: open(saida, "w", encoding="utf-8").write(txt)
    sys.stdout.reconfigure(encoding="utf-8"); print(txt)


main()
