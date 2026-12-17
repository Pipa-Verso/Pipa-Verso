# 06/10 (desempenho: FPS caiu com o trânsito): reduz triângulos onde o modelo é exagerado, com Decimate (colapso, mantém UV).
# Alvos: rodas do Kia ~3,5 mil tri cada, carroceria do Kia ~50 mil no total, rodas do ônibus 3-5 mil. Fusca/Chevette ficam.
import bpy
def tri(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def decimar(o, alvo):
    t = tri(o)
    if t <= alvo: return t, t
    md = o.modifiers.new("dec", 'DECIMATE'); md.decimate_type = 'COLLAPSE'; md.ratio = alvo / t; md.use_collapse_triangulate = True
    with bpy.context.temp_override(object=o, active_object=o): bpy.ops.object.modifier_apply(modifier=md.name)
    return t, tri(o)
rel = []
for k in ("DE", "DD", "TE", "TD"): rel.append(("Kia_Roda_" + k,) + decimar(bpy.data.objects["Kia_Roda_" + k], 3500))
for k, a in (("TE", 5000), ("TD", 5000), ("DE", 3000), ("DD", 3000)): rel.append(("Onibus_Roda_" + k,) + decimar(bpy.data.objects["Onibus_Roda_" + k], a))
corpo = [o for o in bpy.data.collections["Kia"].all_objects if o.type == 'MESH' and "_Roda_" not in o.name and len(o.data.polygons) > 0]
tot = sum(tri(o) for o in corpo); fator = 50000 / tot
for o in corpo:
    t = tri(o)
    if t > 2000: rel.append((o.name,) + decimar(o, max(800, int(t * fator))))
for n, a, b in rel: print(f"{n[:30]:30s} {a:7d} -> {b:6d}")
for c in ("Kia", "Onibus"): print(c, "total agora:", sum(tri(o) for o in bpy.data.collections[c].all_objects if o.type == 'MESH'))
bpy.ops.wm.save_mainfile()
