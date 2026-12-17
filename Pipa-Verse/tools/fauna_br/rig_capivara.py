# Esqueleto da capivara encaixado nas medidas de anat_cap.py (frente −Y, esquerda +X) + pesos próprios (distância^6 com regras por região).
import bpy, bmesh, collections
from mathutils import Vector
g = bpy.data.objects["Capivara"]; col = bpy.data.collections["Capivara_jogo"]; g.location = (0, 0, 0)
if "Capivara_rig" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Capivara_rig"], do_unlink=True)
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear(); g.parent = None
ad = bpy.data.armatures.new("Capivara_rig"); arm = bpy.data.objects.new("Capivara_rig", ad); col.objects.link(arm); ad.display_type = 'STICK'; arm.show_in_front = True
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
O = [("raiz", (0, 0, 0.30), (0, 0, 0.36), None, False),
     ("pelve", (0, 0.30, 0.40), (0, 0.12, 0.44), "raiz", False), ("lombar", (0, 0.12, 0.44), (0, -0.08, 0.45), "pelve", True),
     ("torax", (0, -0.08, 0.45), (0, -0.27, 0.44), "lombar", True), ("pescoco", (0, -0.27, 0.44), (0, -0.40, 0.50), "torax", True),
     ("cabeca", (0, -0.40, 0.50), (0, -0.59, 0.47), "pescoco", True)]
for l, s in (("E", 1), ("D", -1)):
    O += [(f"escapula.{l}", (0.05 * s, -0.13, 0.48), (0.07 * s, -0.20, 0.30), "torax", False),
          (f"braco.{l}", (0.07 * s, -0.20, 0.30), (0.06 * s, -0.15, 0.19), f"escapula.{l}", True),
          (f"antebraco.{l}", (0.06 * s, -0.15, 0.19), (0.05 * s, -0.18, 0.06), f"braco.{l}", True),
          (f"mao.{l}", (0.05 * s, -0.18, 0.06), (0.05 * s, -0.205, 0.015), f"antebraco.{l}", True),
          (f"dedosf.{l}", (0.05 * s, -0.205, 0.015), (0.053 * s, -0.265, 0.005), f"mao.{l}", True),
          (f"coxa.{l}", (0.08 * s, 0.26, 0.38), (0.08 * s, 0.17, 0.22), "pelve", False),
          (f"perna.{l}", (0.08 * s, 0.17, 0.22), (0.072 * s, 0.31, 0.10), f"coxa.{l}", True),
          (f"canela.{l}", (0.072 * s, 0.31, 0.10), (0.076 * s, 0.20, 0.016), f"perna.{l}", True),
          (f"dedost.{l}", (0.076 * s, 0.20, 0.016), (0.077 * s, 0.13, 0.006), f"canela.{l}", True)]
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
    if base in BAIXO and p.z > 0.20: return False
    if n.endswith(".E") and p.x < -0.005: return False
    if n.endswith(".D") and p.x > 0.005: return False
    if base in ("escapula", "braco", "antebraco", "mao", "dedosf") and p.y > -0.02: return False
    if base in ("coxa", "perna", "canela", "dedost") and p.y < 0.08: return False
    if base == "cabeca" and p.y > -0.33: return False
    if base in ("antebraco", "perna") and p.z > 0.17 and abs(p.x) < 0.04: return False      # barriga
    return True
def FATOR(n, p):
    base = n.split(".")[0]
    if base == "coxa": return ss(0.08, 0.17, p.y)
    if base in ("braco", "escapula"): return ss(-0.02, -0.12, p.y)
    return 1.0
W = []
for v in g.data.vertices:
    p = v.co; ds = sorted((dseg(p, b.head_local, b.tail_local), b.name) for b in B if permitido(b.name, p))[:3]
    ws = [(FATOR(n, p) / max(d, 0.003) ** 6, n) for d, n in ds]; ws = [(w, n) for w, n in ws if w > 0] or [(1.0, ds[0][1])]; s = sum(w for w, _ in ws)
    W.append({n: w / s for w, n in ws})
bm = bmesh.new(); bm.from_mesh(g.data); viz = [[e.other_vert(v).index for e in v.link_edges] for v in bm.verts]; bm.free()
for _ in range(4):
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
