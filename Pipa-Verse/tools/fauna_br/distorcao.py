# Distorção da malha nas patas: razão do comprimento de cada aresta (pose / repouso). Conta esmagadas (<0,6) e esticadas (>1,5).
import bpy
def distorcao(prefixos=("coxa", "perna", "canela", "dedost"), g=None):
    g = g or bpy.data.objects[globals().get("OBJ_D", "Gato")]
    grp = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
    ids = {v.index for v in g.data.vertices if grp(v).startswith(prefixos)}
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    rs = []
    for e in g.data.edges:
        a, b = e.vertices
        if a in ids or b in ids:
            l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
            if l0 > 1e-6: rs.append((me.vertices[a].co - me.vertices[b].co).length / l0)
    g.evaluated_get(dg).to_mesh_clear()
    rs.sort(); n = len(rs)
    return {"arestas": n, "esmagadas<0.6": sum(1 for r in rs if r < 0.6), "esticadas>1.5": sum(1 for r in rs if r > 1.5), "min": round(rs[0], 2), "max": round(rs[-1], 2), "p1": round(rs[n // 100], 2), "p99": round(rs[-n // 100], 2)}
if __name__ == "__fila__" and globals().get("MEDIR_AGORA", True):
    print("traseiras", distorcao()); print("dianteiras", distorcao(("braco", "antebraco", "mao", "dedosf")))
