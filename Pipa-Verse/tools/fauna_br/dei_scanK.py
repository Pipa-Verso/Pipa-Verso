src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_onca.py", encoding="utf-8").read()
exec(src.split("CAB_DEIT = (12, -18, 0)")[0])
CAB_DEIT = (12, -18, 0)
grp = lambda pre: [v.index for v in g.data.vertices if dom(v).startswith(pre)]
G = {"pelve": grp(("pelve",)), "lombar": grp(("lombar",)), "coxa": grp(("coxa",)), "perna": grp(("perna",)), "canela": grp(("canela", "dedost")), "rabo": grp(("rabo",))}
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges if dom(g.data.vertices[e.vertices[0]]).startswith(("coxa", "perna", "pelve", "lombar", "canela"))]
def ruins():
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); n = sum(1 for a, b, l0 in E if l0 > 1e-6 and not (0.6 <= (me.vertices[a].co - me.vertices[b].co).length / l0 <= 1.5))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return n
PRM.update(SD=0.30, EH=0.08, RB=-18.5)
for lat in (0.1, 0.2):
    for up in (0.3, 0.45):
        for hd in (0.36, 0.385):
            PRM.update(LAT=lat, UP=up, HD=hd, JZ=0.04); pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
            print(f"LAT {lat} UP {up} HD {hd} | ruins trás {ruins()} |", " ".join(f"{k} {malha_min(v)*1000:.0f}" for k, v in G.items()))
