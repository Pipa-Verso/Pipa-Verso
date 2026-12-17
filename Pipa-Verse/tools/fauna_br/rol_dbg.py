import collections
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\rolar_onca.py", encoding="utf-8").read()
exec(src.split("# passada 1:")[0])
for f in (10, 20, 30, 40):
    com_altura(mistura(*pesos(f)), 0.0, pesos(f)[0])
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    c = collections.Counter(); mn = {}
    for v in me.vertices:
        if v.co.z < 0:
            n = dom(g.data.vertices[v.index]); c[n] += 1; mn[n] = min(mn.get(n, 0), v.co.z)
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    print(f, pesos(f), {k: (c[k], round(mn[k] * 1000)) for k, _ in c.most_common(6)})
