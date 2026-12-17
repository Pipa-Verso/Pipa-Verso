# Prédios médios do Centro com escada de escalar (99): traz do Centro_Reelo.blend os que têm EscadaMao (menos as torres),
# mede se a escada chegava ao telhado por um vão no parapeito e fecha o vão com o parapeito vizinho (mesma técnica aprovada
# nas torres). Remendos ficam na coleção Predios_Remendos, cada um com a propriedade "predio" (nome do prédio-raiz).
import bpy, json, sys
from mathutils import Vector
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/fachadas")
import importlib, fachadas_lib as L; importlib.reload(L)
ORIG = r"D:/Pipa Verse/Pipa-Verse/cenarios/Mapa Relo City/Centro/Centro_Reelo.blend"
DX, DY = 371.0, 371.5

colp = L.colecao("Predios_Escada"); L.limpar_colecao(colp)
colr = L.colecao("Predios_Remendos"); L.limpar_colecao(colr)
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    dst.objects = [n for n in src.objects]
todos = [o for o in dst.objects if o]
escadas = [o for o in todos if "escada_mao" in o.keys()]
def raiz(o):
    while o.parent and not o.parent.name.startswith("Quadra"): o = o.parent
    return o
def desc(o):
    r = [o]
    for c in o.children: r += desc(c)
    return r
manter = set(); pares = []
for e in escadas:
    r = raiz(e)
    if r.name.startswith("Torre_"): continue
    if r not in manter:
        for o in desc(r): colp.objects.link(o); manter.add(o)
        r.location.x += DX; r.location.y += DY
    pares.append((r, e))
bpy.data.batch_remove([o for o in todos if o not in manter])
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()

def raio(x, y, z0=200.0):
    ok, loc, n, i, ob, _ = bpy.context.scene.ray_cast(dg, Vector((x, y, z0)), Vector((0, 0, -1)))
    return (loc.z, ob, i) if ok else (None, None, None)

res = {"fechados": 0, "sem_vao": 0}
for r, e in pares:
    ps = [o for o in desc(r) if o.type == 'MESH' and o is not e]
    vs = [o.matrix_world @ Vector(c) for o in ps for c in o.bound_box]
    x0, x1 = min(v.x for v in vs), max(v.x for v in vs); y0, y1 = min(v.y for v in vs), max(v.y for v in vs); ztop = max(v.z for v in vs)
    eb = [e.matrix_world @ Vector(c) for c in e.bound_box]; ec = Vector((sum(v.x for v in eb) / 8, sum(v.y for v in eb) / 8)); teto = max(v.z for v in eb)
    # face da escada = lado do prédio mais perto da escada
    dist = {"N": abs(ec.y - y1), "S": abs(ec.y - y0), "L": abs(ec.x - x1), "O": abs(ec.x - x0)}
    fe = min(dist, key=dist.get)
    nrm = {"N": Vector((0, 1)), "S": Vector((0, -1)), "L": Vector((1, 0)), "O": Vector((-1, 0))}[fe]; tan = Vector((-nrm.y, nrm.x))
    borda = {"N": y1, "S": y0, "L": x1, "O": x0}[fe]
    a = Vector((ec.x, borda)) if fe in "NS" else Vector((borda, ec.y))
    def ponto(s, dentro=0.1): return a + tan * s - nrm * dentro
    # altura do parapeito = o que tem ao lado da escada (a 1 m), se for mais alto que o topo da escada
    # parapeito ao lado da escada (a 1 m) mais alto que a laje do telhado (1,5 m para dentro)? (nos prédios médios a escada
    # termina na altura do topo do parapeito; nas torres, na laje)
    zv, obv, iv = raio(*ponto(1.0, 0.1)); zr, _, _ = raio(*ponto(0.0, 1.5))
    if zv is None or zr is None or zv < zr + 0.5:
        res["sem_vao"] += 1; continue
    topo_par = zv; teto = zr
    gap = []
    for i in range(-24, 25):
        s = i * 0.05; z, ob, _ = raio(*ponto(s))
        if not (z is not None and z > topo_par - 0.15) and -0.6 <= s <= 0.6: gap.append(s)
    if not gap:
        res["sem_vao"] += 1; continue
    g0, g1 = min(gap) - 0.025, max(gap) + 0.025
    esp = 0.0
    for j in range(1, 80):
        z, ob, _ = raio(*ponto(g1 + 0.3, j * 0.01))
        if z is None or z < topo_par - 0.15: break
        esp = j * 0.01
    mat = obv.material_slots[obv.data.polygons[iv].material_index].material if obv and obv.type == 'MESH' else None
    p0 = a + tan * g0; p1 = a + tan * g1 - nrm * max(esp, 0.12)
    xs = sorted((p0.x, p1.x)); ys = sorted((p0.y, p1.y))
    o = L.caixa_bevel(f"Remendo_{r.name}", colr, None, (xs[1] - xs[0], ys[1] - ys[0], topo_par - teto + 0.02),
                      ((xs[0] + xs[1]) / 2, (ys[0] + ys[1]) / 2, (topo_par + teto - 0.02) / 2), mat, bevel=0.0, seg=1)
    o["predio"] = r.name; o["escada"] = e.name
    me = o.data; uv = me.uv_layers.active or me.uv_layers.new(); M = o.matrix_world
    for f in me.polygons:
        n_ = M.to_3x3() @ f.normal; aa = [abs(n_.x), abs(n_.y), abs(n_.z)]
        for li in f.loop_indices:
            v = M @ me.vertices[me.loops[li].vertex_index].co
            q = (v.x, v.y) if aa[2] >= max(aa[0], aa[1]) else (v.x, v.z) if aa[1] >= aa[0] else (v.y, v.z)
            uv.data[li].uv = (q[0] / 3.0, q[1] / 3.0)
    res["fechados"] += 1
for r, e in pares: e.hide_set(True); e.hide_render = True
print("prédios com escada:", len({r for r, e in pares}), "| escadas:", len(pares), "|", res)
