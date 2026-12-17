TORRES = ["T1", "T2", "T3", "T4", "T5", "T6", "T7", "T8", "T9", "T10", "T11", "T12"]
# Fecha o vão do parapeito onde a escada de escalar chegava ao telhado (09/10/2026) — sem a escada, o vão ficava aberto na beira
# do prédio. Mede tudo nas próprias torres (raios de cima): largura do vão, espessura e altura do parapeito vizinho, material.
import bpy, json, sys
from mathutils import Vector
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/fachadas")
import importlib, fachadas_lib as L; importlib.reload(L)
TORRES = globals().get("TORRES") or ["T1", "T2", "T3", "T4", "T5", "T6", "T7", "T9", "T10", "T11", "T12"]
t = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/elevador/torres.json", encoding="utf-8"))
faces = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/elevador/faces.json"))
dg = bpy.context.evaluated_depsgraph_get()

def raio(x, y):
    ok, loc, n, i, ob, _ = bpy.context.scene.ray_cast(dg, Vector((x, y, 200.0)), Vector((0, 0, -1)))
    if not ok: return (None, None)
    return (loc.z, (ob, i))

for k, d in t.items():
    T = k.split("_")[1]
    if T not in TORRES or T == "T8": continue      # T8: parapeito em arco feito no gerador (sem a faixa de pedra)
    col = L.colecao(f"Elevador_{T}") if T != "T3" else L.colecao("Elevador_T3")
    velho = bpy.data.objects.get(f"{T}_Parapeito_Remendo")
    if velho: bpy.data.objects.remove(velho, do_unlink=True)
    e = [p for nm, p in d["pecas"].items() if nm.startswith("EscadaMao")][0]
    c = [p for nm, p in d["pecas"].items() if nm.startswith("Corpo")][0]
    fe = faces[T]["face_escada"]
    nrm = {"N": Vector((0, 1)), "S": Vector((0, -1)), "L": Vector((1, 0)), "O": Vector((-1, 0))}[fe]
    tan = Vector((-nrm.y, nrm.x))
    ec = Vector(((e["min"][0] + e["max"][0]) / 2, (e["min"][1] + e["max"][1]) / 2))
    borda = {"N": c["max"][1], "S": c["min"][1], "L": c["max"][0], "O": c["min"][0]}[fe]
    topo_par = c["max"][2]; teto = e["max"][2]
    # a = antiga escada projetada na linha da face; ponto(s, dentro) anda s ao longo da face e 'dentro' para dentro
    a = Vector((ec.x, borda)) if fe in "NS" else Vector((borda, ec.y))
    def ponto(s, dentro=0.1): return a + tan * s - nrm * dentro
    perfil = []
    for i in range(-30, 31):
        s = i * 0.05; p = ponto(s); z, ob = raio(p.x, p.y)
        perfil.append((s, z, ob))
    alto = [s for s, z, ob in perfil if z is not None and z > topo_par - 0.15]
    baixos = [s for s, z, ob in perfil if not (z is not None and z > topo_par - 0.15)]
    gap = [s for s in baixos if -0.6 <= s <= 0.6]
    if not gap:
        print(T, "sem vão no parapeito junto à antiga escada"); continue
    g0, g1 = min(gap) - 0.025, max(gap) + 0.025
    # espessura: a partir da face para dentro, até onde o parapeito vizinho (s = g1 + 0.3) deixa de ser alto
    esp = 0.0
    for j in range(1, 80):
        p = ponto(g1 + 0.3, j * 0.01); z, ob = raio(p.x, p.y)
        if z is None or z < topo_par - 0.15: break
        esp = j * 0.01
    _, hit = raio(*ponto(g1 + 0.3, 0.05))       # material da FACE de cima do parapeito vizinho
    mat = None
    if hit and hit[0].type == 'MESH':
        ob_viz, idx = hit; mat = ob_viz.material_slots[ob_viz.data.polygons[idx].material_index].material
    p0 = a + tan * g0; p1 = a + tan * g1 - nrm * max(esp, 0.15)
    xs = sorted((p0.x, p1.x)); ys = sorted((p0.y, p1.y))
    o = L.caixa_bevel(f"{T}_Parapeito_Remendo", col, None, (xs[1] - xs[0], ys[1] - ys[0], topo_par - teto + 0.02),
                      ((xs[0] + xs[1]) / 2, (ys[0] + ys[1]) / 2, (topo_par + teto - 0.02) / 2), mat, bevel=0.0, seg=1)
    # UV em metros, ladrilho 3 m (igual ao resto do concreto/reboco das torres)
    me = o.data; uv = me.uv_layers.active or me.uv_layers.new(); M = o.matrix_world
    for f in me.polygons:
        n_ = M.to_3x3() @ f.normal; aa = [abs(n_.x), abs(n_.y), abs(n_.z)]
        for li in f.loop_indices:
            v = M @ me.vertices[me.loops[li].vertex_index].co
            q = (v.x, v.y) if aa[2] >= max(aa[0], aa[1]) else (v.x, v.z) if aa[1] >= aa[0] else (v.y, v.z)
            uv.data[li].uv = (q[0] / 3.0, q[1] / 3.0)
    print(T, f"vão fechado: largura {g1 - g0:.2f} m, espessura {max(esp, 0.15):.2f} m, altura {topo_par - teto:.2f} m, material {mat.name if mat else None}")
