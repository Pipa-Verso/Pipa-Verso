# Rabo só nas penas da cauda: atrás de y=0,11 peso total; entre 0,06 e 0,11 transição (smoothstep); à frente vai para o corpo.
import bpy
g = bpy.data.objects["Galinha"]; vr = g.vertex_groups["rabo"]; vc = g.vertex_groups["corpo"]
def ss(a, b, x): t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)
mov = 0
for v in g.data.vertices:
    w = next((x.weight for x in v.groups if x.group == vr.index), 0.0)
    if w <= 0: continue
    lim = ss(0.06, 0.11, v.co.y) * ss(0.17, 0.23, v.co.z)
    novo = min(w, lim)
    if novo < w:
        resto = w - novo; mov += 1
        if novo > 1e-4: vr.add([v.index], novo, 'REPLACE')
        else: vr.remove([v.index])
        wc = next((x.weight for x in v.groups if x.group == vc.index), 0.0)
        vc.add([v.index], wc + resto, 'REPLACE')
n = sum(1 for v in g.data.vertices for x in v.groups if x.group == vr.index and x.weight > 0.5)
print("vertices mudados", mov, "rabo agora (peso>0,5)", n)
bpy.ops.wm.save_mainfile()
