import bpy
corpo = bpy.data.objects['Default']
idx = {vg.index: vg.name for vg in corpo.vertex_groups}
cont = {}
for v in corpo.data.vertices:
    if not v.groups: continue
    g = max(v.groups, key=lambda e: e.weight); cont[idx[g.group]] = cont.get(idx[g.group], 0) + 1
print(sorted((n, c) for n, c in cont.items() if 'Hand' not in n))
