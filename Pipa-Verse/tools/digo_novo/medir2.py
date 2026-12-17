import bpy, numpy as np
N = bpy.data.objects["Digo_novo_malha"]
me = N.data; co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
M = np.array(N.matrix_world); co = co @ M[:3, :3].T + M[:3, 3]; x, y, z = co.T
uv = me.uv_layers.active.data; 
# perfil da frente no meio (|x|<0.02): para cada z, y mínimo
for zs in np.arange(1.16, 1.40, 0.02):
    m = (np.abs(x) < 0.02) & (np.abs(z - zs) < 0.006); 
    if m.sum(): print("z %.2f  y frente %.3f  y trás %.3f" % (zs, y[m].min(), y[m].max()))
# lados do pescoço/queixo (|x|=0.06)
for zs in np.arange(1.20, 1.36, 0.02):
    m = (np.abs(x - 0.06) < 0.005) & (np.abs(z - zs) < 0.006)
    if m.sum(): print("x.06 z %.2f y %.3f..%.3f" % (zs, y[m].min(), y[m].max()))
# ilhas (cascas) da malha e onde ficam
import bmesh
bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
vis = np.zeros(len(bm.verts), bool); ilhas = []
for v0 in bm.verts:
    if vis[v0.index]: continue
    pilha = [v0]; vis[v0.index] = True; idx = []
    while pilha:
        v = pilha.pop(); idx.append(v.index)
        for e in v.link_edges:
            o = e.other_vert(v)
            if not vis[o.index]: vis[o.index] = True; pilha.append(o)
    ilhas.append(np.array(idx))
ilhas.sort(key=len, reverse=True)
print("ilhas:", len(ilhas))
for il in ilhas[:15]:
    p = co[il]; print(" n", len(il), "min", p.min(0).round(3), "max", p.max(0).round(3))
bm.free()
