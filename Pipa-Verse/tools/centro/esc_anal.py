import bpy, collections
me = bpy.data.meshes["EscadaMao_ref"]
V = me.vertices
longas = 0; zs = collections.Counter()
for p in me.polygons:
    z = [V[i].co.z for i in p.vertices]; x = [V[i].co.x for i in p.vertices]; y = [V[i].co.y for i in p.vertices]
    if max(z) - min(z) > 2: longas += 1; continue
    if max(x) - min(x) > 0.35: continue        # degrau
    zs[round(sum(z) / len(z), 1)] += 1
print("faces longas", longas)
print("suportes/outros por z:", sorted(zs.items()))
