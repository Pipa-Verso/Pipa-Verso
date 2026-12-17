import bpy, bmesh, collections
from mathutils import Vector
g = bpy.data.objects["Capivara"]; arm = bpy.data.objects["Capivara_rig"]; ad = arm.data
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear()
# ---- pesos
B = ad.bones; BAIXO = ("antebraco", "mao", "dedosf", "perna", "canela", "dedost")
def ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
def dseg(p, a, b): ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
def permitido(n, p):
    base = n.split(".")[0]
    if n == "raiz": return False
    if base in BAIXO and p.z > 0.20: return False
    if n.endswith(".E") and p.x < -0.005: return False
    if n.endswith(".D") and p.x > 0.005: return False
    if base in ("escapula", "braco", "antebraco", "mao", "dedosf") and p.y > -0.02: return False
    if base in ("coxa", "perna", "canela", "dedost") and p.y < 0.02: return False
    if base == "cabeca" and p.y > -0.33: return False
    if base in ("antebraco", "perna") and p.z > 0.17 and abs(p.x) < 0.04: return False      # barriga
    return True
def FATOR(n, p):
    base = n.split(".")[0]
    if base == "coxa":   # raio em volta do quadril (pele da coxa enterrada no corpo), sem linha reta no flanco
        h = B[n].head_local; return ss(0.20, 0.09, (p - Vector((h.x, h.y - 0.04, h.z - 0.06))).length)
    if base == "braco":
        h = B[n].head_local; return ss(0.15, 0.07, (p - Vector((h.x, h.y + 0.02, h.z - 0.03))).length)
    if base == "escapula": return ss(0.0, -0.14, p.y)
    return 1.0
W = []
for v in g.data.vertices:
    p = v.co; ds = sorted((dseg(p, b.head_local, b.tail_local), b.name) for b in B if permitido(b.name, p))[:3]
    ws = [(FATOR(n, p) / max(d, 0.003) ** 6, n) for d, n in ds]; ws = [(w, n) for w, n in ws if w > 0] or [(1.0, ds[0][1])]; s = sum(w for w, _ in ws)
    W.append({n: w / s for w, n in ws})
bm = bmesh.new(); bm.from_mesh(g.data); viz = [[e.other_vert(v).index for e in v.link_edges] for v in bm.verts]; bm.free()
for _ in range(8):
    novo = []
    for i, w in enumerate(W):
        acc = dict((k, x * 2) for k, x in w.items())
        for j in viz[i]:
            for k, x in W[j].items(): acc[k] = acc.get(k, 0) + x
        pv = g.data.vertices[i].co; acc = {k: x * (FATOR(k, pv) if permitido(k, pv) else 0) for k, x in acc.items()}
        top = [kv for kv in sorted(acc.items(), key=lambda kv: -kv[1])[:3] if kv[1] > 0] or list(w.items())[:1]; s = sum(x for _, x in top); novo.append({k: x / s for k, x in top})
    W = novo
# sola rígida: abaixo de 1,5 cm, 100% dedos
for i, w in enumerate(W):
    p = g.data.vertices[i].co
    if p.z < 0.015 and w:
        dom = max(w, key=w.get)
        for pre, ded in (("mao", "dedosf"), ("dedosf", "dedosf"), ("canela", "dedost"), ("dedost", "dedost")):
            if dom.startswith(pre): W[i] = {ded + dom[dom.index("."):]: 1.0}; break
for b in B: g.vertex_groups.new(name=b.name)
for i, w in enumerate(W):
    for n, x in w.items(): g.vertex_groups[n].add([i], x, 'REPLACE')
m = g.modifiers.new("Armature", 'ARMATURE'); m.object = arm; g.parent = arm
print("ossos", len(B), "| dominante:", dict(collections.Counter(max(w, key=w.get) for w in W).most_common()))
bpy.ops.wm.save_mainfile()
