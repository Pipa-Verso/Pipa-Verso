# Esqueleto da capivara encaixado nas medidas de anat_cap.py (frente −Y, esquerda +X) + pesos próprios (distância^6 com regras por região).
import bpy, bmesh, collections
from mathutils import Vector
g = bpy.data.objects["Quati"]; col = bpy.data.collections["Quati_jogo"]; g.location = (0, 0, 0)
if "Quati_rig" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Quati_rig"], do_unlink=True)
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear(); g.parent = None
ad = bpy.data.armatures.new("Quati_rig"); arm = bpy.data.objects.new("Quati_rig", ad); col.objects.link(arm); ad.display_type = 'STICK'; arm.show_in_front = True
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
O = [("raiz", (0, 0, 0.16), (0, 0, 0.20), None, False),
     ("pelve", (0, 0.17, 0.25), (0, 0.06, 0.27), "raiz", False), ("lombar", (0, 0.06, 0.27), (0, -0.04, 0.27), "pelve", True),
     ("torax", (0, -0.04, 0.27), (0, -0.13, 0.25), "lombar", True), ("pescoco", (0, -0.13, 0.25), (0, -0.19, 0.27), "torax", True),
     ("cabeca", (0, -0.19, 0.27), (0, -0.316, 0.19), "pescoco", True)]
RABO = [(0, 0.19, 0.21), (0, 0.23, 0.175), (0, 0.27, 0.135), (0, 0.31, 0.10), (0, 0.35, 0.075), (0, 0.39, 0.065), (0, 0.433, 0.06)]
for i in range(6): O.append((f"rabo{i+1}", RABO[i], RABO[i + 1], "pelve" if i == 0 else f"rabo{i}", i > 0))
for l, s in (("E", 1), ("D", -1)):
    xf = 0.055 if l == "E" else 0.069; xt = 0.053 if l == "E" else 0.068
    O += [(f"escapula.{l}", (0.035 * s, -0.08, 0.29), (xf * s, -0.10, 0.17), "torax", False),
          (f"braco.{l}", (xf * s, -0.10, 0.17), (xf * s, -0.06, 0.11), f"escapula.{l}", True),
          (f"antebraco.{l}", (xf * s, -0.06, 0.11), (xf * 0.95 * s, -0.075, 0.035), f"braco.{l}", True),
          (f"mao.{l}", (xf * 0.95 * s, -0.075, 0.035), (xf * 0.95 * s, -0.09, 0.012), f"antebraco.{l}", True),
          (f"dedosf.{l}", (xf * 0.95 * s, -0.09, 0.012), (xf * s, -0.125, 0.004), f"mao.{l}", True),
          (f"coxa.{l}", (xt * s, 0.14, 0.22), (xt * s, 0.08, 0.14), "pelve", False),
          (f"perna.{l}", (xt * s, 0.08, 0.14), (xt * s, 0.13, 0.06), f"coxa.{l}", True),
          (f"canela.{l}", (xt * s, 0.13, 0.06), (xt * s, 0.09, 0.012), f"perna.{l}", True),
          (f"dedost.{l}", (xt * s, 0.09, 0.012), (xt * s, 0.055, 0.004), f"canela.{l}", True)]
eb = ad.edit_bones
for n, h, t, p, c in O:
    b = eb.new(n); b.head = Vector(h); b.tail = Vector(t)
    if p: b.parent = eb[p]; b.use_connect = c
for b in eb: b.align_roll(Vector((0, 0, 1)) if abs(b.vector.normalized().z) < 0.9 else Vector((0, -1, 0)))
bpy.ops.object.mode_set(mode='OBJECT')
# ---- pesos
B = ad.bones; BAIXO = ("antebraco", "mao", "dedosf", "perna", "canela", "dedost")
def ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
def dseg(p, a, b): ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
def permitido(n, p):
    base = n.split(".")[0]
    if n == "raiz": return False
    if base in BAIXO and p.z > 0.12: return False
    if n.endswith(".E") and p.x < -0.012: return False
    if n.endswith(".D") and p.x > -0.002: return False
    if base.startswith("rabo") and p.y < 0.17: return False
    if not base.startswith("rabo") and base not in ("pelve", "coxa", "perna", "canela", "dedost") and p.y > 0.20: return False
    if base in ("escapula", "braco", "antebraco", "mao", "dedosf") and p.y > 0.01: return False
    if base in ("coxa", "perna", "canela", "dedost") and (p.y < 0.01 or p.y > 0.21): return False
    if base == "cabeca" and p.y > -0.17: return False
    if base in ("antebraco", "perna") and p.z > 0.09 and abs(p.x + 0.007) < 0.025: return False      # barriga
    return True
def FATOR(n, p):
    base = n.split(".")[0]
    if base == "coxa":
        h = B[n].head_local; return ss(0.11, 0.05, (p - Vector((h.x, h.y - 0.02, h.z - 0.03))).length)
    if base == "braco":
        h = B[n].head_local; return ss(0.09, 0.04, (p - Vector((h.x, h.y + 0.01, h.z - 0.02))).length)
    if base == "escapula": return ss(0.01, -0.08, p.y)
    return 1.0
W = []
for v in g.data.vertices:
    p = v.co; ds = sorted((dseg(p, b.head_local, b.tail_local), b.name) for b in B if permitido(b.name, p))[:3]
    ws = [(FATOR(n, p) / max(d, 0.002) ** 6, n) for d, n in ds]; ws = [(w, n) for w, n in ws if w > 0] or [(1.0, ds[0][1])]; s = sum(w for w, _ in ws)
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
    if p.z < 0.010 and w:
        dom = max(w, key=w.get)
        for pre, ded in (("mao", "dedosf"), ("dedosf", "dedosf"), ("canela", "dedost"), ("dedost", "dedost")):
            if dom.startswith(pre): W[i] = {ded + dom[dom.index("."):]: 1.0}; break
for b in B: g.vertex_groups.new(name=b.name)
for i, w in enumerate(W):
    for n, x in w.items(): g.vertex_groups[n].add([i], x, 'REPLACE')
m = g.modifiers.new("Armature", 'ARMATURE'); m.object = arm; g.parent = arm
print("ossos", len(B), "| dominante:", dict(collections.Counter(max(w, key=w.get) for w in W).most_common()))
bpy.ops.wm.save_mainfile()
