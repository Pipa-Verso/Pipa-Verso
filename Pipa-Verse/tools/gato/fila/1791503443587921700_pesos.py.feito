# Pesos próprios do gato: inverso da distância^6 aos segmentos dos ossos permitidos, 3 influências, suavização por vizinhos.
import bpy, bmesh
from mathutils import Vector
g = bpy.data.objects["Gato"]; arm = bpy.data.objects["Gato_rig"]; B = arm.data.bones
BAIXO = ("antebraco", "mao", "dedosf", "perna", "canela", "dedost")
def dseg(p, a, b): ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
def permitido(n, p):
    base = n.split(".")[0]
    if base in BAIXO and p.z > 0.15: return False
    if base == "antebraco" and not (p.z < 0.125 or p.y < -0.095): return False   # barriga não é antebraço
    if base in ("antebraco", "braco") and p.z > 0.06 and abs(p.x - 0.003) < 0.016: return False   # meio do peito não é perna
    if base == "perna" and not (p.z < 0.125 or p.y > 0.07): return False         # nem perna
    if base.startswith("rabo") and p.y < 0.17: return False
    if n.endswith(".E") and p.x < -0.005: return False
    if n.endswith(".D") and p.x > 0.012: return False
    if base in ("escapula", "braco", "antebraco", "mao", "dedosf") and p.y > 0.03: return False
    if base in ("coxa", "perna", "canela", "dedost") and p.y < 0.0: return False
    if base == "cabeca" and p.y > -0.17: return False
    if base == "braco" and p.y > -0.03: return False        # barriga entre as patas: transição gradual (FATOR)
    if base == "escapula" and p.y > -0.03: return False
    if base == "coxa" and p.y < -0.01: return False
    if n == "raiz" or base == "orelha": return False   # orelhas têm pesos próprios (orelhas.py)
    return True
def _ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
def FATOR(n, p):
    base = n.split(".")[0]
    meio = _ss(0.008, 0.025, abs(p.x - 0.003))     # linha do meio da barriga: só a coluna
    if base == "coxa": return _ss(-0.01, 0.08, p.y) * (meio if p.z < 0.17 else 1)
    if base in ("braco", "escapula"): return _ss(-0.03, -0.10, p.y) * (meio if p.z < 0.17 else 1)
    return 1.0
W = []
for v in g.data.vertices:
    p = v.co; ds = [(dseg(p, b.head_local, b.tail_local), b.name) for b in B if permitido(b.name, p)]
    ds.sort(); top = ds[:3]; ws = [(FATOR(n, p) / max(d, 0.002) ** 6, n) for d, n in top]
    ws = [(w, n) for w, n in ws if w > 0] or [(1.0, top[0][1])]; s = sum(w for w, _ in ws); s = sum(w for w, _ in ws)
    W.append({n: w / s for w, n in ws})
# suavização: 2 passadas pela média dos vizinhos (conectados)
bm = bmesh.new(); bm.from_mesh(g.data); viz = [[e.other_vert(v).index for e in v.link_edges] for v in bm.verts]; bm.free()
for _ in range(4):
    novo = []
    for i, w in enumerate(W):
        acc = dict((k, x * 2) for k, x in w.items()); n = 2
        for j in viz[i]:
            for k, x in W[j].items(): acc[k] = acc.get(k, 0) + x
            n += 1
        pv = g.data.vertices[i].co
        acc = {k: x * (FATOR(k, pv) if permitido(k, pv) else 0) for k, x in acc.items()}   # regras valem também depois de suavizar
        top = [kv for kv in sorted(acc.items(), key=lambda kv: -kv[1])[:3] if kv[1] > 0] or list(w.items())[:1]
        s = sum(x for _, x in top); novo.append({k: x / s for k, x in top})
    W = novo
g.vertex_groups.clear()
for b in B: g.vertex_groups.new(name=b.name)
for i, w in enumerate(W):
    for n, x in w.items(): g.vertex_groups[n].add([i], x, 'REPLACE')
import collections; c = collections.Counter(max(w, key=w.get) for w in W); print("dominante:", dict(c.most_common()))
bpy.ops.wm.save_mainfile()
