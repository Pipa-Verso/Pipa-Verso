import itertools, bpy, collections
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_onca.py", encoding="utf-8").read()
exec(src.split("CAB_DEIT = (12, -18, 0)")[0])
CAB_DEIT = (12, -18, 0)
grp = lambda pre: [v.index for v in g.data.vertices if dom(v).startswith(pre)]
G = {"pelve": grp(("pelve", "lombar")), "coxa": grp(("coxa",)), "perna": grp(("perna",)), "canela": grp(("canela", "dedost")), "rabo": grp(("rabo",))}
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges if dom(g.data.vertices[e.vertices[0]]).startswith(("coxa", "perna", "pelve", "lombar", "canela", "dedost"))]
def ruins():
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-6]
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return sum(1 for r in rs if r > 1.5 or r < 0.6), round(max(rs), 2)
res = []
for jx, jy, kx, hd in itertools.product((0.04, 0.09), (0.0, 0.08), (0.3, 0.8), (0.36, 0.385)):
    PRM.update(SD=0.30, HD=hd, EH=0.08, RB=-18.5, JZ=0.04, JX=jx, JY=jy, KX=kx, KZ=0.3)
    pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1); n, mx = ruins(); h = {k: round(malha_min(v) * 1000) for k, v in G.items()}
    res.append((n, mx, jx, jy, kx, hd, h))
res.sort(key=lambda r: r[0])
for r in res[:8]: print("ruins %d máx %.2f | JX %.2f JY %.2f KX %.1f HD %.3f | %s" % r)
