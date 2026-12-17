# 16/10/2026 — Cap. 2 (Bíblia: "Digo aponta para a oficina improvisada no quintal"): a oficina da Bia/do Digo no quintal de
# grama atrás da casa G125. Puxadinho de telha ondulada em postes de eucalipto encostado na parede de trás, bancada de
# madeira com o material de pipa (assets de Elementos Lojas: papel de seda, cola, tesoura, cones de linha, varetas de bambu,
# painel perfurado, engradados, banco, cesto, rádio, lâmpada), pipas penduradas na parede e um varal de
# rabiolas. Conferidor: nada atravessa nada, tudo apoiado no chão/na bancada, nada dentro da parede.
import bpy, bmesh, math
from mathutils import Vector, Matrix
O = bpy.data.objects
col = bpy.data.collections.get("Oficina_Quintal") or bpy.data.collections.new("Oficina_Quintal")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
# limpa a rodada anterior: só os assets importados (raízes OF_<asset> da coleção Oficina_assets) ficam
for o in list(col.objects):
    if not any(o.name == "OF_" + k or (o.parent is not None and o.parent.name == "OF_" + k) for k in
               ("varetas", "seda", "linha", "cola", "colab", "tesoura", "painel", "eng_mad", "eng_pla", "banco", "cesto", "lampada", "radio", "filtro")):
        bpy.data.objects.remove(o, do_unlink=True)

def bb(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])

def bbs(objs):
    a = None
    for o in objs:
        if o.type != 'MESH': continue
        m, M = bb(o)
        a = (m, M) if a is None else (Vector([min(a[0][i], m[i]) for i in range(3)]), Vector([max(a[1][i], M[i]) for i in range(3)]))
    return a

# ---- onde: parede de trás da G125 e chão do quintal
casa = [o for o in O if o.name.startswith("Casa_G125") and o.type == 'MESH']
cm, cM = bbs(casa)
PAREDE = cm.y                                         # face de trás da casa (y)
dg = bpy.context.evaluated_depsgraph_get()
def chao(x, y):
    ok, loc, n, i, ob, mt = bpy.context.scene.ray_cast(dg, Vector((x, y, 20)), Vector((0, 0, -1)))
    return loc.z if ok else 0.0
X0, X1 = cm.x + 0.6, cm.x + 7.6                       # 7 m de oficina, começando 0,6 m da quina
Y0 = PAREDE - 3.2                                     # 3,2 m de fundo de puxadinho
# no jogo o quintal é a grama plana na altura da casa (Chao_grama_cidade y = −0,08, medido no Unity); o "Morro_miolo"
# deste arquivo do Blender não existe ali no jogo e sai da cópia
if O.get("Morro_miolo"): bpy.data.objects.remove(O["Morro_miolo"], do_unlink=True)
Z = -0.08
print("parede de trás y=%.2f chão z=%.2f casa x %.2f…%.2f" % (PAREDE, Z, cm.x, cM.x))

def mat(nome, cor, rug=0.8, metal=0.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF"); b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    return m
M_MAD = mat("OF_madeira", (0.42, 0.28, 0.16)); M_MAD2 = mat("OF_madeira_clara", (0.62, 0.47, 0.30)); M_EUC = mat("OF_eucalipto", (0.48, 0.40, 0.31))
M_TELHA = mat("OF_telha_fibro", (0.62, 0.62, 0.60), 0.9); M_FIO = mat("OF_fio", (0.9, 0.9, 0.85)); M_MET = mat("OF_metal", (0.3, 0.3, 0.32), 0.4, 0.8)

def caixa(nome, a, b, m, rot=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector(((v.co.x + .5) * (b[0] - a[0]), (v.co.y + .5) * (b[1] - a[1]), (v.co.z + .5) * (b[2] - a[2])))
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free(); me.materials.append(m)
    o = bpy.data.objects.new(nome, me); col.objects.link(o); o.location = a
    return o

def cilindro(nome, base, alt, r, m, n=10):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r, depth=alt)
    for v in bm.verts: v.co.z += alt / 2
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free(); me.materials.append(m)
    o = bpy.data.objects.new(nome, me); col.objects.link(o); o.location = base
    return o

# ---- puxadinho: 4 postes de eucalipto na frente, viga, caibros e telha ondulada caindo da parede para os postes
ALT_PAREDE, ALT_POSTE = 2.55, 2.20
xs = [X0 + 0.15, X0 + 2.35, X0 + 4.65, X1 - 0.15]
for k, x in enumerate(xs): cilindro(f"OF_poste_{k}", Vector((x, Y0 + 0.1, Z)), ALT_POSTE, 0.055, M_EUC)
caixa("OF_viga", (X0, Y0 + 0.04, Z + ALT_POSTE), (X1, Y0 + 0.16, Z + ALT_POSTE + 0.12), M_EUC)
caixa("OF_viga_parede", (X0, PAREDE - 0.10, Z + ALT_PAREDE - 0.10), (X1, PAREDE - 0.005, Z + ALT_PAREDE + 0.02), M_EUC)
inc = math.atan2((ALT_PAREDE + 0.02) - (ALT_POSTE + 0.12), PAREDE - (Y0 + 0.1))
for k in range(6):
    x = X0 + 0.2 + k * (X1 - X0 - 0.4) / 5
    c = caixa(f"OF_caibro_{k}", (0, 0, 0), (0.06, (PAREDE - 0.012 - (Y0 - 0.15)) / math.cos(inc), 0.05), M_MAD)
    c.location = (x - 0.03, Y0 - 0.15, Z + ALT_POSTE + 0.12); c.rotation_euler = (inc, 0, 0)
# telha ondulada (fibrocimento): ondas em seno, 3 mm de espessura, 0,1 m acima dos caibros
bm = bmesh.new(); comp = (PAREDE - 0.015 - (Y0 - 0.45)) / math.cos(inc); larg = (X1 - X0) + 0.3; nx = 120; ny = 2
for j in range(ny + 1):
    for i in range(nx + 1):
        x = -0.15 + larg * i / nx; y = -0.3 + comp * j / ny          # beiral de 30 cm na frente, termina rente à parede
        bm.verts.new((x, y, 0.025 * math.sin(2 * math.pi * x / 0.177)))
bm.verts.ensure_lookup_table()
for j in range(ny):
    for i in range(nx):
        a = j * (nx + 1) + i; bm.faces.new([bm.verts[a], bm.verts[a + 1], bm.verts[a + nx + 2], bm.verts[a + nx + 1]])
me = bpy.data.meshes.new("OF_telha"); bm.to_mesh(me); bm.free(); me.materials.append(M_TELHA)
t = bpy.data.objects.new("OF_telha", me); col.objects.link(t)
t.location = (X0, Y0 - 0.15, Z + ALT_POSTE + 0.12 + 0.05 + 0.03); t.rotation_euler = (inc, 0, 0)
sol = t.modifiers.new("espessura", 'SOLIDIFY'); sol.thickness = 0.006

# ---- bancada: tampo de tábuas, pés, prateleira de baixo — encostada na parede de trás, no meio do puxadinho
BX0, BX1, BY1 = X0 + 1.6, X0 + 4.0, PAREDE - 0.04
BY0 = BY1 - 0.75; BZ = Z + 0.86
for k in range(5): caixa(f"OF_tabua_{k}", (BX0, BY0 + k * 0.15, BZ - 0.04), (BX1, BY0 + k * 0.15 + 0.145, BZ), M_MAD2)
for k, (x, y) in enumerate([(BX0 + 0.05, BY0 + 0.05), (BX1 - 0.12, BY0 + 0.05), (BX0 + 0.05, BY1 - 0.12), (BX1 - 0.12, BY1 - 0.12)]):
    caixa(f"OF_pe_{k}", (x, y, Z), (x + 0.07, y + 0.07, BZ - 0.04), M_MAD)
caixa("OF_prateleira_baixo", (BX0 + 0.12, BY0 + 0.12, Z + 0.25), (BX1 - 0.12, BY1 - 0.12, Z + 0.28), M_MAD)

# ---- assets: põe cada um no tamanho real, apoiado onde tem que estar (base no chão/tampo)
def asset(k, alvo_maior, pos, giro=0.0, apoio=None):
    raiz = O["OF_" + k]
    filhos = [o for o in raiz.children_recursive if o.type == 'MESH']
    raiz.rotation_euler = (0, 0, math.radians(giro)); raiz.scale = (1, 1, 1); raiz.location = (0, 0, 0)
    bpy.context.view_layer.update()
    m, M = bbs(filhos); maior = max(M - m)
    s = alvo_maior / maior if alvo_maior else 1.0
    raiz.scale = (s, s, s); bpy.context.view_layer.update()
    m, M = bbs(filhos)
    base = Vector(((m.x + M.x) / 2, (m.y + M.y) / 2, m.z))
    raiz.location = Vector(pos) - base + Vector((0, 0, (apoio if apoio is not None else Z)))
    bpy.context.view_layer.update()
    return raiz

asset("seda", 0.70, (BX0 + 0.55, BY0 + 0.35, 0), 0, BZ)                  # rolo/pilha de papel de seda no tampo
asset("cola", 0.12, (BX0 + 1.10, BY0 + 0.25, 0), 20, BZ)
asset("colab", 0.14, (BX0 + 1.22, BY0 + 0.22, 0), 0, BZ)
asset("tesoura", 0.25, (BX0 + 1.45, BY0 + 0.30, 0), 35, BZ)
asset("linha", 0.45, (BX0 + 1.95, BY0 + 0.45, 0), 0, BZ)
asset("radio", 0.25, (BX1 - 0.22, BY1 - 0.18, 0), 180, BZ)
asset("painel", 1.6, (BX0 + 1.2, PAREDE - 0.04, 0), 90, BZ + 0.18)        # painel perfurado na parede, acima da bancada
asset("varetas", 1.0, (X0 + 0.75, PAREDE - 0.25, 0))                     # feixe de varetas de bambu em pé no canto
asset("eng_pla", 0.62, (X1 - 1.4, PAREDE - 0.40, 0), 90)
asset("eng_mad", 1.05, (X1 - 0.70, PAREDE - 0.75, 0), 0)
asset("banco", 0.48, (BX0 + 1.1, BY0 - 0.45, 0), 0)
asset("cesto", 0.42, (BX0 - 0.45, PAREDE - 0.35, 0))
# filtro de barro removido a pedido do Eduardo (16/10)
asset("lampada", 0.16, ((X0 + X1) / 2, PAREDE - 1.2, 0), 0, Z + ALT_POSTE - 0.05)   # lâmpada pendurada embaixo da telha

# ---- pipas penduradas na parede (as da Bia) e varal de rabiolas entre dois postes
def pipa_parede(nome, c, h, cor):
    bm = bmesh.new(); pts = [(0, 0.55 * h), (0.42 * h, 0.08 * h), (0, -0.45 * h), (-0.42 * h, 0.08 * h)]
    vs = [bm.verts.new((x, 0, z)) for x, z in pts]; bm.faces.new(vs)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free(); me.materials.append(mat("OF_" + nome, cor, 0.7))
    o = bpy.data.objects.new(nome, me); col.objects.link(o); o.location = c
    o.modifiers.new("esp", 'SOLIDIFY').thickness = 0.004
for k, (dx, h, cor) in enumerate([(-0.9, 0.55, (0.85, 0.2, 0.2)), (0.0, 0.62, (0.95, 0.75, 0.15)), (0.95, 0.5, (0.2, 0.45, 0.85))]):
    pipa_parede(f"OF_pipa_parede_{k}", Vector(((X0 + X1) / 2 + 1.9 + dx * 0.0 + k * 0.75, PAREDE - 0.02, Z + 1.75)), h, cor)
fio = cilindro("OF_varal", Vector((xs[0], Y0 + 0.1, Z + 1.95)), xs[1] - xs[0], 0.004, M_FIO, 6)
fio.rotation_euler = (0, math.radians(90), 0)
for k in range(9):
    x = xs[0] + 0.2 + k * (xs[1] - xs[0] - 0.4) / 8
    c = caixa(f"OF_rabiola_{k}", (x - 0.04, Y0 + 0.095, Z + 1.66), (x + 0.04, Y0 + 0.105, Z + 1.945), mat("OF_rab%d" % (k % 3), [(0.9, 0.2, 0.25), (0.98, 0.8, 0.2), (0.25, 0.5, 0.9)][k % 3], 0.7))

# ---- conferidor: nada atravessa nada (caixas), nada dentro da parede da casa, tudo acima do chão
bpy.context.view_layer.update()
grupos = {}
for o in list(col.objects) + list(bpy.data.collections["Oficina_assets"].objects):
    if o.type != 'MESH': continue
    r = o
    while r.parent is not None and not r.name.startswith("OF_"): r = r.parent
    if o.name.startswith("OF_"): r = o
    while r.parent is not None and r.parent.name.startswith("OF_"): r = r.parent
    grupos.setdefault(r.name, []).append(o)
caixas = {k: bbs(v) for k, v in grupos.items()}
juntos = {("OF_viga", "OF_poste"), ("OF_caibro", "OF_viga"), ("OF_caibro", "OF_telha"), ("OF_tabua", "OF_pe"), ("OF_prateleira", "OF_pe"),
          ("OF_varal", "OF_poste"), ("OF_rabiola", "OF_varal"), ("OF_caibro", "OF_viga_parede"), ("OF_telha", "OF_viga_parede"), ("OF_tabua", "OF_tabua")}
def par_ok(a, b):
    for p, q in juntos:
        if (a.startswith(p) and b.startswith(q)) or (a.startswith(q) and b.startswith(p)): return True
    return False
prob = []
nomes = sorted(caixas)
for i, a in enumerate(nomes):
    A = caixas[a]
    if A[0].y < PAREDE - 0.001 and A[1].y > PAREDE + 0.002: prob.append(f"{a} entra na parede")
    if A[0].z < Z - 0.02: prob.append(f"{a} abaixo do chão ({A[0].z - Z:+.3f})")
    for b in nomes[i + 1:]:
        if par_ok(a, b): continue
        B = caixas[b]
        if all(A[0][k] < B[1][k] - 0.003 and B[0][k] < A[1][k] - 0.003 for k in range(3)): prob.append(f"{a} × {b}")
print("CONFERIDOR:", "zero problemas" if not prob else prob)
bpy.ops.wm.save_mainfile()
