# T5 (18/11/2026): carretéis de quebrada para a Reelo Pipas — latinha, garrafa PET e lata de leite, cada um como
# "carretilha caseira": o recipiente no lugar do tambor do carretel_manivela APROVADO (05/10), com o MESMO toco de eixo
# (mão esquerda), o MESMO braço e puxador da manivela (mão direita). Assim as poses aprovadas (empinar, recolher, segurar na
# loja) continuam valendo: o envelope no eixo X é o mesmo (−0,1011 … 0,0967 m) e o raio fica ≤ o da aba antiga (48,3 mm).
# Roda pelo MCP do Blender: exec(open(<este arquivo>).read()). Cria tudo na cena "T5_Carreteis" (não toca nas outras cenas).
import bpy, bmesh, math, os

RAIZ = "D:/Pipa Verse/Pipa-Verse/"
FONTE = RAIZ + "PipaVerse-Unity63/Assets/PipaVerse/FonteGlb/CarretelManivela/carretel_manivela.glb"
CENA = "T5_Carreteis"
X0, X1 = -0.0483, 0.0483      # faces externas das abas do carretel aprovado = espaço do recipiente
N = 32                         # segmentos em volta (leve, sem facetar a 30 cm da câmera)

sc = bpy.data.scenes.get(CENA) or bpy.data.scenes.new(CENA)
for o in list(sc.objects): bpy.data.objects.remove(o, do_unlink=True)

# ---------------------------------------------------------------- base: eixo + manivela do carretel aprovado
antes = set(bpy.data.objects)
# importa com a cena T5 ativa na janela (override só de cena deixava a base no view layer errado e o depsgraph caía)
win = bpy.context.window_manager.windows[0]
cena_antes = win.scene
win.scene = sc
with bpy.context.temp_override(window=win, scene=sc, view_layer=sc.view_layers[0]):
    bpy.ops.import_scene.gltf(filepath=FONTE)
fonte = [o for o in bpy.data.objects if o not in antes and o.type == 'MESH'][0]
MAT_MADEIRA, MAT_LINHA = fonte.data.materials[0], fonte.data.materials[1]
MAT_MADEIRA.name = "t5_madeira"; MAT_LINHA.name = "t5_linha"

def pecas_manivela():
    """Ilhas do carretel aprovado que ficam: toco do eixo (x<−0,048), braço e puxador da manivela (x>0,046, fora das abas)."""
    bm = bmesh.new(); bm.from_mesh(fonte.data)
    vis = set(); fora = []
    for v in bm.verts:
        if v in vis: continue
        comp = []; pilha = [v]; vis.add(v)
        while pilha:
            a = pilha.pop(); comp.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in vis: vis.add(b); pilha.append(b)
        xs = [c.co.x for c in comp]; rs = [math.hypot(c.co.y, c.co.z) for c in comp]
        manter = max(xs) <= -0.0480 or (min(xs) >= 0.0460 and max(rs) < 0.046)
        if not manter: fora.extend(comp)
    bmesh.ops.delete(bm, geom=fora, context='VERTS')
    for f in bm.faces: f.material_index = 0
    return bm

def mat(nome, cor, metal=0.0, rug=0.5, alfa=1.0, img=None):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*cor, 1.0)
    b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rug
    b.inputs["Alpha"].default_value = alfa
    if alfa < 1.0:
        m.surface_render_method = 'BLENDED' if hasattr(m, "surface_render_method") else m.surface_render_method
        try: m.blend_method = 'BLEND'
        except Exception: pass
    for n in [n for n in nt.nodes if n.type == 'TEX_IMAGE']: nt.nodes.remove(n)
    if img is not None:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    return m

def imagem(nome, w, h, f):
    """Textura própria (sem marca): f(u, v) -> (r, g, b) em 0..1."""
    img = bpy.data.images.get(nome) or bpy.data.images.new(nome, w, h)
    img.scale(w, h)
    px = [0.0] * (w * h * 4)
    for j in range(h):
        for i in range(w):
            r, g, b = f(i / w, j / h); k = 4 * (j * w + i)
            px[k:k + 4] = (r, g, b, 1.0)
    img.pixels = px
    img.pack()
    return img

def torno(bm, perfil, mi, uvs, n=N, tampa0=False, tampa1=False, lobos=None):
    """Sólido de revolução no eixo X: perfil = [(x, r)]; lobos(theta, x) -> fator do raio (fundo petalóide da PET)."""
    uvl = bm.loops.layers.uv.verify()
    aneis = []
    for (x, r) in perfil:
        anel = []
        for k in range(n):
            t = 2 * math.pi * k / n
            rr = r * (lobos(t, x) if lobos else 1.0)
            anel.append(bm.verts.new((x, rr * math.cos(t), rr * math.sin(t))))
        aneis.append(anel)
    comp = [0.0]
    for a in range(1, len(perfil)):
        comp.append(comp[-1] + math.hypot(perfil[a][0] - perfil[a - 1][0], perfil[a][1] - perfil[a - 1][1]))
    tot = max(comp[-1], 1e-6)
    for a in range(len(aneis) - 1):
        for k in range(n):
            k2 = (k + 1) % n
            f = bm.faces.new((aneis[a][k], aneis[a][k2], aneis[a + 1][k2], aneis[a + 1][k]))
            f.material_index = mi; f.smooth = True
            for lp, (kk, aa) in zip(f.loops, ((k, a), (k + 1, a), (k + 1, a + 1), (k, a + 1))):
                lp[uvl].uv = (kk / n * uvs[0], comp[aa] / tot * uvs[1])
    for usar, anel, x in ((tampa0, aneis[0], perfil[0][0]), (tampa1, aneis[-1], perfil[-1][0])):
        if not usar: continue
        c = bm.verts.new((x, 0, 0))
        for k in range(n):
            f = bm.faces.new((anel[k], anel[(k + 1) % n], c) if anel is aneis[-1] else (anel[(k + 1) % n], anel[k], c))
            f.material_index = mi; f.smooth = True
            for lp in f.loops:
                p = lp.vert.co; lp[uvl].uv = (0.5 + p.y * 5, 0.5 + p.z * 5)
    return aneis

def linha_enrolada(bm, rc, meia):
    """Linha enrolada em volta do recipiente (raio externo rc), barriguda nas pontas, submalha 1 (material da linha)."""
    e = 0.0045
    torno(bm, [(-meia - 0.002, rc - 0.0005), (-meia, rc + e * 0.6), (-meia + 0.004, rc + e), (meia - 0.004, rc + e), (meia, rc + e * 0.6), (meia + 0.002, rc - 0.0005)],
          1, (8.0, 6.0))

def eixo_interno(bm, x0, x1):
    torno(bm, [(x0, 0.0105), (x1, 0.0105)], 0, (1.0, 1.0), n=12, tampa0=True, tampa1=True)

def objeto(nome, bm, mats):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.get(nome)
    if me is not None: bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    o = bpy.data.objects.new(nome, me); sc.collection.objects.link(o)
    try: me.set_sharp_from_angle(angle=math.radians(40))
    except Exception: pass
    return o

# ---------------------------------------------------------------- texturas próprias (sem marca, sem texto)
def rot_latinha(u, v):
    onda = 0.5 + 0.12 * math.sin(u * 2 * math.pi * 3)
    if abs(v - onda) < 0.05: return (0.97, 0.95, 0.9)            # faixa branca ondulada
    if v > onda: return (0.85, 0.12, 0.1)                         # vermelho
    return (0.95, 0.66, 0.08)                                     # laranja
def rot_lata(u, v):
    if 0.18 < v < 0.26 or 0.74 < v < 0.82: return (0.12, 0.33, 0.7)  # faixas azuis
    if 0.36 < v < 0.64:
        cx = (u * 6) % 1.0
        return (0.98, 0.98, 0.96) if (cx - 0.5) ** 2 + ((v - 0.5) * 3) ** 2 < 0.06 else (0.93, 0.88, 0.72)  # bolinhas brancas
    return (0.93, 0.88, 0.72)                                     # creme
IMG_LAT = imagem("t5_latinha_rotulo", 256, 128, rot_latinha)
IMG_LEI = imagem("t5_lata_rotulo", 256, 128, rot_lata)

M_ALU = mat("t5_aluminio", (0.82, 0.83, 0.85), metal=1.0, rug=0.28)
M_LAT = mat("t5_latinha_pintura", (1, 1, 1), metal=0.6, rug=0.32, img=IMG_LAT)
M_PET = mat("t5_pet", (0.86, 0.93, 0.95), metal=0.0, rug=0.08, alfa=0.38)
M_ACO = mat("t5_aco_lata", (0.74, 0.75, 0.77), metal=1.0, rug=0.35)
M_ROT = mat("t5_lata_rotulo", (1, 1, 1), metal=0.0, rug=0.6, img=IMG_LEI)
M_TAMPA = mat("t5_tampa_plastica", (0.95, 0.83, 0.15), metal=0.0, rug=0.45)

# ---------------------------------------------------------------- 1) latinha de 269 ml (Ø 66 mm × 96 mm)
bm = pecas_manivela()
R = 0.033
torno(bm, [(X0, 0.0), (X0 + 0.0045, 0.012), (X0 + 0.0012, 0.0235), (X0, 0.0262), (X0 + 0.0018, 0.0300), (X0 + 0.0060, 0.0326), (X0 + 0.0090, R)],
      2, (1.0, 1.0))                                                       # fundo em domo + aro de apoio
torno(bm, [(X0 + 0.0090, R), (X1 - 0.0110, R)], 3, (1.0, 1.0))           # corpo pintado
torno(bm, [(X1 - 0.0110, R), (X1 - 0.0050, 0.0300), (X1 - 0.0010, 0.0272), (X1, 0.0268), (X1 - 0.0004, 0.0258), (X1 - 0.0030, 0.0250), (X1 - 0.0030, 0.0)],
      2, (1.0, 1.0))                                                       # ombro, gargalo, aro e tampa
linha_enrolada(bm, R, 0.015)
objeto("carretel_latinha", bm, [MAT_MADEIRA, MAT_LINHA, M_ALU, M_LAT])

# ---------------------------------------------------------------- 2) garrafa PET de 1,5 L cortada (Ø 90 mm), fundo petalóide, cabo de madeira por dentro
bm = pecas_manivela()
R = 0.045
def petalas(t, x):
    peso = max(0.0, 1.0 - (x - X0) / 0.016)
    return 1.0 - 0.10 * peso * (0.5 + 0.5 * math.cos(5 * t))
torno(bm, [(X0 + 0.006, 0.0), (X0 + 0.004, 0.010), (X0, 0.024), (X0 + 0.002, 0.036), (X0 + 0.008, 0.043), (X0 + 0.016, R),
           (-0.004, R), (-0.002, R - 0.0025), (0.002, R - 0.0025), (0.004, R),          # gomo da cintura
           (X1 - 0.002, R), (X1, R), (X1, R - 0.0006), (X1 - 0.002, R - 0.0006), (-0.004, R - 0.0006), (X0 + 0.016, R - 0.0006),
           (X0 + 0.0086, 0.0424), (X0 + 0.0026, 0.0354), (X0 + 0.0006, 0.024), (X0 + 0.0046, 0.010), (X0 + 0.0066, 0.0)],
      2, (1.0, 1.0), lobos=petalas)                                     # parede fina (corte na borda de +X)
eixo_interno(bm, X0 + 0.004, X1 - 0.0005)
linha_enrolada(bm, R, 0.020)
objeto("carretel_pet", bm, [MAT_MADEIRA, MAT_LINHA, M_PET])

# ---------------------------------------------------------------- 3) lata de leite em pó (Ø 96 mm), aros dobrados e tampa plástica
bm = pecas_manivela()
R = 0.0480
torno(bm, [(X0, 0.0), (X0 + 0.0006, 0.044), (X0, 0.0462), (X0 + 0.0006, 0.0486), (X0 + 0.003, 0.0484), (X0 + 0.004, R)], 2, (1.0, 1.0))
torno(bm, [(X0 + 0.004, R), (X1 - 0.012, R)], 3, (1.0, 1.0))
torno(bm, [(X1 - 0.012, R), (X1 - 0.0115, 0.0486), (X1, 0.0486), (X1 + 0.0002, 0.046), (X1 - 0.001, 0.0), ], 4, (1.0, 1.0))
linha_enrolada(bm, R, 0.017)
objeto("carretel_lata", bm, [MAT_MADEIRA, MAT_LINHA, M_ACO, M_ROT, M_TAMPA])

bpy.data.objects.remove(fonte, do_unlink=True)
sc.view_layers[0].update()
# lado a lado para ver
for i, nome in enumerate(["carretel_latinha", "carretel_pet", "carretel_lata"]):
    bpy.data.objects[nome].location = (0, (i - 1) * 0.16, 0)
result = {o.name: len(o.data.polygons) for o in sc.objects}
