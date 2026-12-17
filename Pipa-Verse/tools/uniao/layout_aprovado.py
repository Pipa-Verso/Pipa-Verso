# Disposição da planta geral aprovada (Reelo-City-Planta-Geral-Aprovada-para-3D.html), em metros, Vila fixa na origem.
# Centro no meio; Laje Nova em cima à esquerda; Parque em cima à direita; Praça à direita abaixo do Parque; Arena embaixo no
# centro (ao lado do lado PLANO da Vila, y >= 6); Vila embaixo à esquerda com o morro dela no sul = extremidade do mapa.
import bpy, bmesh
POS = {   # centro local de cada bairro no mundo (x, y, z) — nenhum bairro abaixo da Vila (morro sul = extremidade)
    "Bairro_LajeNova": (-10.0, 290.0, 0.25),
    "Bairro_Arena":    (371.0, 49.0, 0.0),
    "Bairro_Centro":   (340.0, 343.5, 0.0),
    "Bairro_Parque":   (736.0, 439.0, 0.0),
    "Bairro_Praca":    (736.0, 151.0, 0.0),
}
for n, p in POS.items():
    e = bpy.data.objects.get(n)
    if e: e.location = p; print(n, "->", p)
# gramado próprio da Arena: corta (bisect) no limite da calçada externa (±172 × −155..120 local) e apaga o que sobra fora
ter = [o for o in bpy.data.collections["Bairro_Arena"].all_objects if o.type == 'MESH' and o.name.split(".")[0] == "Terreno"]
for o in ter:
    bm = bmesh.new(); bm.from_mesh(o.data)
    for co, no in (((172, 0, 0), (1, 0, 0)), ((-172, 0, 0), (-1, 0, 0)), ((0, 120, 0), (0, 1, 0)), ((0, -155, 0), (0, -1, 0))):
        g = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=g, plane_co=co, plane_no=no, clear_outer=True)
    bm.to_mesh(o.data); bm.free(); o.data.update(); print("Terreno da Arena recortado:", o.name, len(o.data.polygons), "faces")
for c in ("Terreno_cidade", "Ruas_ligacao", "Arvores_morro"):
    col = bpy.data.collections.get(c)
    if col:
        ids = list(col.objects)
        if ids: bpy.data.batch_remove(ids=ids)
bpy.context.view_layer.update()
