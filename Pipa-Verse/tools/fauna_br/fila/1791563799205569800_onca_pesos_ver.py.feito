import bpy, collections
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]
dom = collections.Counter(g.vertex_groups[max(v.groups, key=lambda x: x.weight).group].name for v in g.data.vertices if v.groups)
print("dominantes:", dict(sorted(dom.items())))
print("ossos sem ponto dominante:", [b.name for b in arm.data.bones if b.name not in dom])
B = arm.data.bones
for n in ("dedosf.E", "dedosf.D", "dedost.E", "dedost.D", "mao.E", "mao.D"):
    h, t = B[n].head_local, B[n].tail_local
    perto = [v for v in g.data.vertices if (v.co - (h + t) / 2).length < 0.06]
    print(n, "pontos a <6 cm:", len(perto), "| dominantes deles:", collections.Counter(g.vertex_groups[max(v.groups, key=lambda x: x.weight).group].name for v in perto if v.groups).most_common(4))
