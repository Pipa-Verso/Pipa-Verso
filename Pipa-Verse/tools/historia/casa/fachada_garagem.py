# 16/10/2026 — fachada da casa do jogador (G131) combinando com o interior aprovado: a parte oeste (Porta_04, toldo vermelho)
# vira a garagem — vão de 2,40 × 2,10 m na parede e nas pedras, portão de enrolar de aço galvanizado (igual ao de dentro),
# trilhos, puxador e soleira. A janela, a mureta debaixo dela e a verga (Liso/Metal a 2,16 m) ficam intactas.
# Conferidor: o portão fica dentro do vão e não encosta na janela, na verga nem nas pedras que sobraram.
import bpy, bmesh
from mathutils import Vector

SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\casa_jogador\Fachada_G131.blend"
O = bpy.data.objects
VX0, VX1, VZ1 = -40.82, -38.55, 2.10          # VX0 encosta na pedra de canto (vai até −40,84)          # vão (mundo): x de/até, altura
FRENTE = 54.85                                 # face da parede da frente (y)


def bb(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]


def caixa(nome, col, x0, y0, z0, x1, y1, z1, m):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((x0 + (v.co.x + 0.5) * (x1 - x0), y0 + (v.co.y + 0.5) * (y1 - y0), z0 + (v.co.z + 0.5) * (z1 - z0)))
    uvl = bm.loops.layers.uv.new()
    for f in bm.faces:
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        for l in f.loops:
            c = l.vert.co; l[uvl].uv = (c.y, c.z) if ax == 0 else (c.x, c.z) if ax == 1 else (c.x, c.y)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); col.objects.link(o); me.materials.append(m)
    return o


def cor(nome, c, rug, metal=0.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*c, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    return m


# ---------------- 1) tira a Porta_04 e o toldo dela (o toldo da Porta_03 fica)
for n in ("Casa_G131_Porta_04", "Toldo_Casa_G131_estrutura", "Toldo_Casa_G131_lona"):
    if O.get(n): bpy.data.objects.remove(O[n], do_unlink=True)

# ---------------- 2) vão na parede, nas pedras e nas marcas (booleano aplicado)
col = bpy.data.collections["G131"]
corte = caixa("Corte_Garagem", col, VX0, FRENTE - 0.9, -0.2, VX1, FRENTE + 0.6, VZ1, cor("corte", (1, 0, 0), 1))
for n in ("Casa_G131_Paredes_fcb554", "Casa_G131_Pedras", "Casa_G131_Marcas"):
    o = O.get(n)
    if o is None or o.get("vao_garagem"):
        continue
    md = o.modifiers.new("vao", "BOOLEAN"); md.operation = "DIFFERENCE"; md.object = corte; md.solver = "EXACT"
    bpy.context.view_layer.objects.active = o
    with bpy.context.temp_override(object=o, active_object=o):
        bpy.ops.object.modifier_apply(modifier="vao")
    o["vao_garagem"] = True
bpy.data.objects.remove(corte, do_unlink=True)
# peças soltas de pedra (moldura e verga da porta antiga) e marcas que o booleano não tira: apaga as faces dentro do vão
for n, ztopo in (("Casa_G131_Pedras", 2.45), ("Casa_G131_Marcas", VZ1)):
    o = O[n]; mw = o.matrix_world
    bm = bmesh.new(); bm.from_mesh(o.data)
    if n == "Casa_G131_Marcas":
        # as marcas (manchas) são planos grandes: corta na borda do vão e apaga só o pedaço de dentro
        inv = mw.inverted()
        for xc in (VX0, VX1):
            co = inv @ Vector((xc, 0, 0)); no = (inv.to_3x3() @ Vector((1, 0, 0))).normalized()
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no)
        co = inv @ Vector((0, 0, VZ1)); no = (inv.to_3x3() @ Vector((0, 0, 1))).normalized()
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no)
        dentro = [f for f in bm.faces if (lambda c: VX0 < c.x < VX1 and c.y > FRENTE - 0.5 and c.z < VZ1)(mw @ f.calc_center_median())]
        bmesh.ops.delete(bm, geom=dentro, context="FACES")
    ilhas, visto = [], set()
    for f in bm.faces:
        if f.index in visto: continue
        pilha, ilha = [f], []
        while pilha:
            g = pilha.pop()
            if g.index in visto: continue
            visto.add(g.index); ilha.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in visto: pilha.append(h)
        ilhas.append(ilha)
    apagar = []
    for ilha in ilhas:
        c = sum((mw @ f.calc_center_median() for f in ilha), Vector()) / len(ilha)
        if VX0 - 0.05 <= c.x <= VX1 + 0.05 and c.y > FRENTE - 0.5 and c.z < ztopo:
            apagar += ilha
    bmesh.ops.delete(bm, geom=list(set(apagar)), context="FACES")
    bm.to_mesh(o.data); bm.free(); o.data.update()
    print(n, "faces apagadas no vão:", len(set(apagar)))

# ---------------- 3) portão de enrolar (lâminas onduladas de aço galvanizado), trilhos, puxador, soleira
gal = cor("Portao_Galvanizado", (0.58, 0.6, 0.62), 0.38, 0.85)
trilho = cor("Portao_Trilho", (0.16, 0.24, 0.32), 0.45, 0.6)
concreto = cor("Soleira_Concreto", (0.62, 0.61, 0.58), 0.9)
portao = bpy.data.collections.get("Portao_Garagem") or bpy.data.collections.new("Portao_Garagem")
if portao.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(portao)
for o in list(portao.objects): bpy.data.objects.remove(o, do_unlink=True)
Y0 = FRENTE - 0.30                               # lâminas recuadas 30 cm dentro do vão (o portão fica na espessura da parede)
n = int(VZ1 / 0.075)
for i in range(n):
    z = i * VZ1 / n
    caixa(f"Portao_Lamina{i:02d}", portao, VX0 + 0.04, Y0, z + 0.004, VX1 - 0.04, Y0 + 0.02 + (0.012 if i % 2 else 0.0), z + VZ1 / n - 0.004, gal)
caixa("Portao_Trilho_E", portao, VX0, Y0 - 0.03, 0.0, VX0 + 0.04, Y0 + 0.05, VZ1, trilho)
caixa("Portao_Trilho_D", portao, VX1 - 0.04, Y0 - 0.03, 0.0, VX1, Y0 + 0.05, VZ1, trilho)
xm = (VX0 + VX1) / 2
caixa("Portao_Puxador", portao, xm - 0.15, Y0 + 0.034, 0.25, xm + 0.15, Y0 + 0.06, 0.28, trilho)
caixa("Portao_Fechadura", portao, xm - 0.02, Y0 + 0.034, 0.30, xm + 0.02, Y0 + 0.05, 0.36, trilho)
caixa("Garagem_Soleira", portao, VX0, Y0 - 0.25, -0.04, VX1, FRENTE + 0.25, 0.02, concreto)

# ---------------- 4) conferidor
bpy.context.view_layer.update()
def sobrepoe(a, b, f=0.002): return all(a[0][i] < b[1][i] - f and b[0][i] < a[1][i] - f for i in range(3))
problemas = []
fixos = [O[n] for n in ("Casa_G131_Janela_02", "Casa_G131_Vidros", "Casa_G131_Liso_ffe9a8", "Casa_G131_Metal_2a2d31") if O.get(n)]
for p in portao.objects:
    if p.name == "Garagem_Soleira": continue
    a = bb(p)
    if a[0][0] < VX0 - 1e-3 or a[1][0] > VX1 + 1e-3 or a[1][2] > VZ1 + 1e-3: problemas.append(f"{p.name} fora do vão")
    for q in fixos:
        if sobrepoe(a, bb(q)): problemas.append(f"{p.name} × {q.name}")
# nada das pedras/parede sobrou dentro do vão (amostra de pontos no meio do vão, na frente da parede)
for nome in ("Casa_G131_Pedras", "Casa_G131_Paredes_fcb554", "Casa_G131_Marcas"):
    o = O[nome]; inv = o.matrix_world.inverted()
    for x in (VX0 + 0.1, VX0 + 0.55, xm, VX1 - 0.55, VX1 - 0.1):
        for z in (0.05, 0.3, 1.0, 1.8, 2.05):
            orig = inv @ Vector((x, FRENTE + 1.0, z)); d = (inv.to_3x3() @ Vector((0, -1, 0))).normalized()
            ok, loc, nor, idx = o.ray_cast(orig, d, distance=1.6)
            if ok: problemas.append(f"{nome} ainda no vão em x={x:.2f} z={z:.1f} (y={(o.matrix_world @ loc).y:.2f})")
print("CONFERIDOR:", "zero problemas" if not problemas else problemas)
if not problemas:
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
    print("salvo")
