QS = range(0, 20)
# montar_bmx: por quadro, tornozelo dos dois pés, sola × chão, corpo × bike (fora mão-manopla), com a bike animada
import bpy, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ACAO = globals().get("ACAO", "montar_bmx")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; C = bpy.data.objects["Default"]; R = bpy.data.objects["BMX_Azul"]
G.animation_data.action = bpy.data.actions[ACAO]; R.animation_data.action = bpy.data.actions[ACAO + "_bike"]
PECAS = [o.name for o in R.children if o.type == "MESH"]
nomes = {gr.index: gr.name for gr in C.vertex_groups}
dono = [nomes[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices]
W = G.matrix_world; pb = G.pose.bones; O = W.translation.copy(); O.z = 0
a = G.animation_data.action; G.animation_data.action = None
for b in pb: b.matrix_basis.identity()
bpy.context.view_layer.update()
def ang(l):
    c = (W @ pb[l + "Foot"].head - W @ pb[l + "Leg"].head).normalized(); f = (W @ pb[l + "ToeBase"].head - W @ pb[l + "Foot"].head).normalized()
    return math.degrees(c.angle(f))
n0 = {l: ang(l) for l in ("Left", "Right")}
G.animation_data.action = a
def permitido(n, peca): return "Hand" in n and peca.startswith("Grip")
QS = globals().get("QS", range(0, 46))
for fr in QS:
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
            r = t.find_nearest(p, 0.04)
            if r[0] is not None and r[3] < perto[0]: perto = (r[3], dono[i], nm)
    tz = {l: round(n0[l] - ang(l)) for l in ("Left", "Right")}
    sola = {l: round((min(p.z for i, p in enumerate(vw) if dono[i].startswith((l + "Foot", l + "Toe"))) - O.z) * 1000) for l in ("Left", "Right")}
    print(f"{fr:2d} tornozelo E {tz['Left']:+d}° D {tz['Right']:+d}° | sola mm E {sola['Left']} D {sola['Right']} | corpo-bike {perto[0]*1000:.0f} mm ({perto[1]} x {perto[2]})")
