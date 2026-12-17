ACAO = "parado_bike"
# pedalar: tornozelo dos dois pés, corpo x bike (fora mão-manopla, sola-pedal e bunda-selim), sola sobre o pedal
import bpy, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; C = bpy.data.objects["Default"]; R = bpy.data.objects.get("unified-face")
G.animation_data.action = bpy.data.actions[globals().get("ACAO", "pedalar")]
PECAS = ["Body", "Handler_Part", "Front_Wheel", "Rear_Wheel", "Crankset", "Pendal_Left", "Pendal_R", "Saddle"]
nomes = {gr.index: gr.name for gr in C.vertex_groups}
dono = [nomes[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices]
W = G.matrix_world; pb = G.pose.bones
G.animation_data.action, a = None, G.animation_data.action
for b in pb: b.matrix_basis.identity()
bpy.context.view_layer.update()
def ang(l):
    c = (W @ pb[l + "Foot"].head - W @ pb[l + "Leg"].head).normalized(); f = (W @ pb[l + "ToeBase"].head - W @ pb[l + "Foot"].head).normalized()
    return math.degrees(c.angle(f))
n0 = {l: ang(l) for l in ("Left", "Right")}
G.animation_data.action = a
def permitido(n, peca):
    if "Hand" in n and peca == "Handler_Part": return True
    if ("Foot" in n or "Toe" in n) and peca.startswith("Pendal"): return True
    if peca == "Saddle" and (n.startswith("Hips") or "UpLeg" in n or n.startswith("Spine")): return True
    return False
pior = {}
for fr in (0, 15, 30, 45):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    arv = {}
    for nm in PECAS:
        o = bpy.data.objects[nm]; m = o.evaluated_get(dg).to_mesh()
        arv[nm] = BVHTree.FromPolygons([o.matrix_world @ v.co for v in m.vertices], [tuple(p.vertices) for p in m.polygons]); o.evaluated_get(dg).to_mesh_clear()
    mc = C.evaluated_get(dg).to_mesh(); vw = [C.matrix_world @ v.co for v in mc.vertices]; C.evaluated_get(dg).to_mesh_clear()
    perto = (9, "", "")
    for i, p in enumerate(vw):
        for nm, t in arv.items():
            if permitido(dono[i], nm): continue
            r = t.find_nearest(p, 0.03)
            if r[0] is not None and r[3] < perto[0]: perto = (r[3], dono[i], nm)
    tz = {l: round(n0[l] - ang(l)) for l in ("Left", "Right")}
    # sola sobre o pedal: vértices do pé abaixo do topo do pedal, dentro da área dele
    sola = {}
    for l, pn in (("Left", "Pendal_Left"), ("Right", "Pendal_R")):
        po = bpy.data.objects[pn]; cs = [po.matrix_world @ Vector(c) for c in po.bound_box]
        mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        pes = [p for i, p in enumerate(vw) if dono[i].startswith(l + ("Foot", "Toe")[0]) or dono[i].startswith(l + "Toe")]
        dentro = [p for p in pes if mn.x <= p.x <= mx.x and mn.y <= p.y <= mx.y]
        sola[l] = round((min(p.z for p in dentro) - mx.z) * 1000, 1) if dentro else None
    print(f"{fr:2d} tornozelo E {tz['Left']:+d}° D {tz['Right']:+d}° | corpo-bike {perto[0]*1000:.1f} mm ({perto[1]} x {perto[2]}) | sola-pedal mm E {sola['Left']} D {sola['Right']}")
