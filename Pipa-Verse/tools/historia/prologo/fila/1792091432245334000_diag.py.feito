import bpy
for nome in ("Edredom_Adulto",):
    o = bpy.data.objects[nome]; me = o.data; rep = list(o["arestas_repouso"])
    print(nome, "arestas", len(me.edges), "repouso", len(rep))
    lst = []
    for i, e in enumerate(me.edges):
        if i >= len(rep): break
        a, b = me.vertices[e.vertices[0]], me.vertices[e.vertices[1]]
        L = (a.co - b.co).length
        if L / max(rep[i], 1e-6) > 1.35 and L - rep[i] > 0.004:
            lst.append((round(L / rep[i], 2), round(rep[i]*1000, 1), round(L*1000, 1), tuple(round(c, 3) for c in (o.matrix_world @ a.co))))
    lst.sort(reverse=True)
    for x in lst[:12]: print("  ", x)
