exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\je_t2.py", encoding="utf-8").read().replace("for f in (28, 45, 60, 85, 120):", "for f in ():"))
montar(60); p = pos()
ds = sorted((((p[i] - V((2 * x0 - p[j].x, p[j].y, p[j].z))).length), i, j) for i, j in par)
for d, i, j in ds[-6:]:
    v = o.data.vertices[i]; gs = sorted(((g.weight, o.vertex_groups[g.group].name) for g in v.groups), reverse=True)[:3]
    vj = o.data.vertices[j]; gj = sorted(((g.weight, o.vertex_groups[g.group].name) for g in vj.groups), reverse=True)[:3]
    print(round(d*1000,1), tuple(round(x,3) for x in p0[i]), gs, "| par", tuple(round(x,3) for x in p0[j]), gj)
