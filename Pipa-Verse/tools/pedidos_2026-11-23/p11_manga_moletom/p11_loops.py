# P11 (25/11/2026) — roda DENTRO do Blender ao vivo: acrescenta arestas (loops) SÓ na faixa da axila/barriga da manga do
# Moletom_CORRIGIDO, dos dois lados. Cada triângulo inteiro dentro da faixa vira 4 (corte no meio das 3 arestas); os da borda
# da faixa são fechados em triângulos. UV e pesos dos vértices novos saem interpolados (meio da aresta).
# Faixa (espaço do Blender: x lado, z cima):
#   - manga: 0,150 <= |x| <= 0,345 m e a metade de baixo do tubo (normal z < 0,30);
#   - axila no tronco: painel logo abaixo da costura, 0,115 <= |x| <= 0,215 m e 0,905 <= z <= 1,045 m.
import bpy, bmesh, numpy as np

X0, X1, NZ = 0.150, 0.345, 0.30
TX0, TX1, TZ0, TZ1 = 0.115, 0.215, 0.905, 1.045


def na_faixa(v):
    x = abs(v.co.x); z = v.co.z
    manga = X0 <= x <= X1 and v.normal.z < NZ and z > 0.88
    axila = TX0 <= x <= TX1 and TZ0 <= z <= TZ1
    return manga or axila


def contar(ob):
    me = ob.data; bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    f = [fa for fa in bm.faces if all(na_faixa(v) for v in fa.verts)]
    r = {"verts_na_faixa": sum(1 for v in bm.verts if na_faixa(v)), "faces_inteiras_na_faixa": len(f),
         "esq": sum(1 for fa in f if fa.calc_center_median().x > 0), "dir": sum(1 for fa in f if fa.calc_center_median().x < 0)}
    bm.free(); return r


def marcar_grupo(ob, nome="P11_FAIXA"):
    """Grupo de vértices só para olhar a faixa na tela (não é osso: o exportador ignora grupos que começam com P11_)."""
    me = ob.data
    idx = [v.index for v in me.vertices if na_faixa(v)]
    return idx


def _area(a, b, c): return ((b.co - a.co).cross(c.co - a.co)).length * 0.5


def subdividir(ob):
    """Corta no meio as arestas dos triângulos inteiros da faixa e fecha tudo em triângulos:
    canto original com os dois vizinhos novos -> corta o canto; quadrilátero que sobra -> a diagonal de maior área mínima
    (nunca a que deixaria um triângulo de área zero sobre a aresta cortada)."""
    me = ob.data; n0v, n0f = len(me.vertices), len(me.polygons)
    if me.has_custom_normals:
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bm.normal_update()
    lay = bm.verts.layers.int["p11_solda0"]; lo = bm.loops.layers.int["orig_v"]
    faces = [fa for fa in bm.faces if all(na_faixa(v) for v in fa.verts)]
    arestas = list({e for fa in faces for e in fa.edges})
    r = bmesh.ops.bisect_edges(bm, edges=arestas, cuts=1)
    novos = [g for g in r["geom_split"] if isinstance(g, bmesh.types.BMVert)]
    for v in novos: v[lay] = -1
    pend = [fa for fa in bm.faces if len(fa.verts) > 3]
    while pend:
        fa = pend.pop()
        if not fa.is_valid or len(fa.verts) <= 3: continue
        vs = list(fa.verts); n = len(vs); feito = False
        for i, v in enumerate(vs):
            a, b = vs[i - 1], vs[(i + 1) % n]
            if v[lay] >= 0 and a[lay] < 0 and b[lay] < 0:
                nf, _ = bmesh.utils.face_split(fa, a, b); pend += [fa, nf]; feito = True; break
        if feito: continue
        melhor = None
        for i in range(n):
            for j in range(i + 2, n):
                if i == 0 and j == n - 1: continue
                if n == 4:
                    p = [vs[i], vs[(i + 1) % n], vs[j]]; q = [vs[j], vs[(j + 1) % n], vs[i]]
                    val = min(_area(*p), _area(*q))
                else: val = -(vs[i].co - vs[j].co).length
                if melhor is None or val > melhor[0]: melhor = (val, vs[i], vs[j])
        nf, _ = bmesh.utils.face_split(fa, melhor[1], melhor[2]); pend += [fa, nf]
    for fa in bm.faces:
        for l in fa.loops:
            if l.vert[lay] < 0: l[lo] = -1
    bm.normal_update()
    areas = [fa.calc_area() for fa in bm.faces]
    info = {"faces_inteiras": len(faces), "arestas_cortadas": len(arestas), "novos": len(novos), "nao_tri": sum(1 for fa in bm.faces if len(fa.verts) != 3),
            "degeneradas": sum(1 for a in areas if a < 1e-9), "menor_area_mm2": min(areas) * 1e6}
    bm.to_mesh(me); bm.free(); me.update()
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    info["verts"] = (n0v, len(me.vertices)); info["faces"] = (n0f, len(me.polygons))
    return info
