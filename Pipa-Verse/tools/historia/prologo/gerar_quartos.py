# Prólogo do Pipa Verso (Bíblia Mestra P1, "PRÓLOGO · A CAIXA") — gera os dois quartos no Blender aberto na tela.
#  Quarto_Adulto  (presente): cena 1 — notificações, caixa da infância com fotos, papel colorido, pipinha dourada e carretel riscado.
#  Quarto_Crianca (passado) : cena 2 — criação por fragmentos de memória: espelho (rosto/cabelo), roupas sobre a cama
#                              (estilo), caderno escolar (nome); a voz fora do quarto pergunta o apelido.
# Rodar pela fila: tools/historia/prologo/bl.sh tools/historia/prologo/gerar_quartos.py
# Cada objeto é um objeto próprio (lei "mapa por objeto"); medidas em metros, Z para cima.
import bpy, bmesh, math, os
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
TEX = os.path.join(RAIZ, "Texturas gratuitas")
ASSETS = os.path.join(RAIZ, "Elementos Cenario")
SAIDA = os.path.join(RAIZ, "cenarios", "prologo", "Prologo_Quartos.blend")

# ------------------------------------------------------------------ limpeza (só o que este gerador cria)
for nome in ("Quarto_Adulto", "Quarto_Crianca"):
    col = bpy.data.collections.get(nome)
    if col:
        for o in list(col.all_objects):
            bpy.data.objects.remove(o, do_unlink=True)
        for c in list(col.children_recursive):
            bpy.data.collections.remove(c)
        bpy.data.collections.remove(col)
for o in list(bpy.data.objects):
    if o.name in ("Cube", "Light", "Camera"):
        bpy.data.objects.remove(o, do_unlink=True)

bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)   # sobras da rodada anterior

# ------------------------------------------------------------------ materiais
def mat_cor(nome, cor, rug=0.6, met=0.0, emis=None, forca=0.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True   # cor sempre regravada (gerador roda de novo)
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*cor, 1)
    b.inputs["Roughness"].default_value = rug
    b.inputs["Metallic"].default_value = met
    if emis:
        b.inputs["Emission Color"].default_value = (*emis, 1)
        b.inputs["Emission Strength"].default_value = forca
    return m


def mat_tex(nome, pasta, base, escala=1.0, tinta=None):
    """PBR das Texturas gratuitas (cor/normal/rugosidade). tinta multiplica a cor (paredes pintadas)."""
    m = bpy.data.materials.get(nome)
    if m:
        return m
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes.get("Principled BSDF")
    coord = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (escala, escala, escala)
    nt.links.new(coord.outputs["UV"], mp.inputs["Vector"])

    def img(arq, cor_dados):
        p = os.path.join(TEX, pasta, arq)
        if not os.path.exists(p):
            return None
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(p, check_existing=True)
        if not cor_dados:
            n.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mp.outputs["Vector"], n.inputs["Vector"])
        return n

    c = img(base + "_cor.jpg", True)
    if c:
        if tinta:
            mx = nt.nodes.new("ShaderNodeMix")
            mx.data_type = "RGBA"
            mx.blend_type = "MULTIPLY"
            mx.inputs["Factor"].default_value = 1.0
            nt.links.new(c.outputs["Color"], mx.inputs[6])
            mx.inputs[7].default_value = (*tinta, 1)
            nt.links.new(mx.outputs[2], b.inputs["Base Color"])
        else:
            nt.links.new(c.outputs["Color"], b.inputs["Base Color"])
    r = img(base + "_rugosidade.jpg", False)
    if r:
        nt.links.new(r.outputs["Color"], b.inputs["Roughness"])
    nm = img(base + "_normal.jpg", False)
    if nm:
        nn = nt.nodes.new("ShaderNodeNormalMap")
        nn.inputs["Strength"].default_value = 0.6
        nt.links.new(nm.outputs["Color"], nn.inputs["Color"])
        nt.links.new(nn.outputs["Normal"], b.inputs["Normal"])
    return m


# ------------------------------------------------------------------ geometria
COL = None


def colecao(nome, pai=None):
    c = bpy.data.collections.new(nome)
    (pai or bpy.context.scene.collection).children.link(c)
    return c


def caixa(nome, tam, pos, mat, chanfro=0.0, rot=(0, 0, 0)):
    """Caixa com o canto de baixo-centro em pos (x, y, z do chão do objeto)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * tam[0], v.co.y * tam[1], (v.co.z + 0.5) * tam[2]))
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nome, me)
    COL.objects.link(o)
    o.location = pos
    o.rotation_euler = [math.radians(a) for a in rot]
    me.materials.append(mat)
    if chanfro > 0:
        md = o.modifiers.new("chanfro", "BEVEL")
        md.width = chanfro
        md.segments = 3
        md.limit_method = "ANGLE"
    uv_cubo(o)
    return o


def uv_cubo(o):
    """UV por projeção de caixa em metros (texturas com escala de mundo)."""
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.new("UV") if not bm.loops.layers.uv else bm.loops.layers.uv[0]
    for f in bm.faces:
        n = f.normal
        for l in f.loops:
            p = l.vert.co
            if abs(n.z) >= max(abs(n.x), abs(n.y)):
                l[uv].uv = (p.x, p.y)
            elif abs(n.x) >= abs(n.y):
                l[uv].uv = (p.y, p.z)
            else:
                l[uv].uv = (p.x, p.z)
    bm.to_mesh(me)
    bm.free()


def cilindro(nome, raio, alt, pos, mat, rot=(0, 0, 0), lados=24):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=lados, radius1=raio, radius2=raio, depth=alt)
    for v in bm.verts:
        v.co.z += alt / 2
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nome, me)
    COL.objects.link(o)
    o.location = pos
    o.rotation_euler = [math.radians(a) for a in rot]
    me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = True
    uv_cubo(o)
    return o


def parede_com_vaos(nome, comp, alt, esp, pos, rot_z, vaos, mat):
    """Parede ao longo de X local (comprimento comp) com vãos [(x0, x1, z0, z1)] recortados por boolean."""
    p = caixa(nome, (comp, esp, alt), (0, 0, 0), mat)
    p.location = pos
    p.rotation_euler = (0, 0, math.radians(rot_z))
    for i, (x0, x1, z0, z1) in enumerate(vaos):
        cx = (x0 + x1) / 2 - comp / 2
        corte = caixa(f"{nome}_corte{i}", (x1 - x0, esp * 4, z1 - z0), (0, 0, 0), mat)
        corte.parent = p
        corte.location = (cx, 0, z0)
        md = p.modifiers.new(f"vao{i}", "BOOLEAN")
        md.object = corte
        md.operation = "DIFFERENCE"
        corte.hide_render = True
        corte.display_type = "WIRE"
        corte.hide_set(True)
    return p


def importar_glb(arq, nome, alvo_tam, pos, rot_z=0):
    """Importa um asset de Elementos Cenario e encaixa no tamanho (largura, profundidade, altura) pedido."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=arq)
    novos = [o for o in bpy.data.objects if o not in antes]
    if not novos:
        return None
    raiz = bpy.data.objects.new(nome, None)
    COL.objects.link(raiz)
    for o in novos:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        COL.objects.link(o)
        if o.parent is None:
            o.parent = raiz
    bpy.context.view_layer.update()
    pts = []
    for o in novos:
        if o.type == "MESH":
            pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    tam = mx - mn
    # largura = maior lado horizontal; encaixa largura e altura separadamente (porta/janela têm proporção própria)
    lado = max(tam.x, tam.y)
    sx = alvo_tam[0] / max(lado, 1e-4)
    sz = alvo_tam[2] / max(tam.z, 1e-4)
    centro = (mn + mx) / 2
    for o in novos:
        if o.parent == raiz:
            o.location -= Vector((centro.x, centro.y, mn.z))
    raiz.scale = (sx, sx, sz)
    if tam.y > tam.x:
        rot_z += 90
    raiz.rotation_euler = (0, 0, math.radians(rot_z))
    raiz.location = pos
    return raiz


def tecido_dobrado(nome, cor, larg, prof, alt, pos, rot=0):
    m = mat_cor(f"Tecido_{nome}", cor, 0.9)
    return caixa(nome, (larg, prof, alt), pos, m, chanfro=min(alt * 0.45, 0.02), rot=(0, 0, rot))


# ======================================================================= QUARTO DA CRIANÇA (passado)
COL = colecao("Quarto_Crianca")
LX, LY, H, E = 3.2, 3.6, 2.7, 0.12   # largura (x), fundo (y), pé-direito, espessura da parede
O = Vector((0, 0, 0))

m_vermelhao = mat_cor("Piso_Vermelhao", (0.30, 0.045, 0.03), 0.28)
m_parede_c = mat_tex("Parede_Amarela", "concreto", "concreto", 0.6, tinta=(1.0, 0.86, 0.55))
m_rodape = mat_cor("Rodape_Vermelhao", (0.40, 0.09, 0.06), 0.4)
m_teto = mat_cor("Teto_Branco", (0.92, 0.91, 0.88), 0.85)
m_madeira = mat_tex("Madeira", "madeira", "madeira", 1.2)
m_madeira_esc = mat_tex("Madeira_Escura", "madeira", "madeira", 1.2, tinta=(0.45, 0.30, 0.22))
m_lencol = mat_cor("Lencol_Azul", (0.20, 0.42, 0.75), 0.9)
m_colchao = mat_cor("Colchao", (0.92, 0.90, 0.84), 0.9)
m_espelho = mat_cor("Espelho", (0.85, 0.88, 0.9), 0.02, 1.0)
m_papel = mat_cor("Papel_Caderno", (0.96, 0.95, 0.90), 0.8)
m_capa = mat_cor("Capa_Caderno", (0.15, 0.55, 0.35), 0.6)
m_espiral = mat_cor("Espiral", (0.6, 0.6, 0.62), 0.3, 1.0)
m_lampada = mat_cor("Lampada", (1, 0.95, 0.8), 0.2, 0, (1, 0.9, 0.7), 6.0)

caixa("Piso", (LX, LY, 0.04), O + Vector((LX / 2, LY / 2, -0.04)), m_vermelhao)
caixa("Teto", (LX, LY, 0.06), O + Vector((LX / 2, LY / 2, H)), m_teto)
# paredes: fundo (janela), frente, esquerda (porta), direita
parede_com_vaos("Parede_Fundo", LX + 2 * E, H, E, O + Vector((LX / 2, LY + E / 2, 0)), 0, [(1.0, 2.2, 0.95, 2.05)], m_parede_c)
caixa("Parede_Frente", (LX + 2 * E, E, H), O + Vector((LX / 2, -E / 2, 0)), m_parede_c)
parede_com_vaos("Parede_Porta", LY, H, E, O + Vector((-E / 2, LY / 2, 0)), 90, [(0.35, 1.20, 0.0, 2.10)], m_parede_c)
caixa("Parede_Direita", (E, LY, H), O + Vector((LX + E / 2, LY / 2, 0)), m_parede_c)
for n, t, p in (("Rodape_Fundo", (LX, 0.015, 0.08), (LX / 2, LY - 0.008, 0)), ("Rodape_Direita", (0.015, LY, 0.08), (LX - 0.008, LY / 2, 0)),
                ("Rodape_Frente", (LX, 0.015, 0.08), (LX / 2, 0.008, 0))):
    caixa(n, t, O + Vector(p), m_rodape)

janela = importar_glb(os.path.join(ASSETS, "Janelas", "window.glb"), "Janela", (1.2, 0.15, 1.1), O + Vector((1.6, LY + E / 2, 0.95)))
porta = importar_glb(os.path.join(ASSETS, "Portas", "wooden_door.glb"), "Porta", (0.85, 0.1, 2.1), O + Vector((-E / 2, 0.775, 0)), 90)

# cama de solteiro encostada na parede direita: as roupas da criação ficam em cima
cx, cy = LX - 0.50, 1.55
caixa("Cama_Estrado", (0.95, 1.95, 0.32), O + Vector((cx, cy, 0.0)), m_madeira, 0.01)
caixa("Cama_Cabeceira", (0.95, 0.05, 0.85), O + Vector((cx, cy + 0.975, 0.0)), m_madeira, 0.01)
caixa("Cama_Colchao", (0.88, 1.88, 0.16), O + Vector((cx, cy, 0.32)), m_colchao, 0.03)
caixa("Cama_Lencol", (0.90, 1.40, 0.02), O + Vector((cx, cy - 0.22, 0.48)), m_lencol, 0.01)
caixa("Cama_Travesseiro", (0.55, 0.32, 0.11), O + Vector((cx, cy + 0.72, 0.48)), m_colchao, 0.04)
# três conjuntos de roupa (Roupas_1..3): camiseta dobrada + bermuda; o jogador escolhe o estilo inicial
cores = [((0.85, 0.20, 0.18), (0.20, 0.25, 0.45)), ((0.98, 0.80, 0.20), (0.12, 0.12, 0.14)), ((0.25, 0.65, 0.40), (0.55, 0.45, 0.30))]
for i, (c1, c2) in enumerate(cores):
    y = cy + 0.35 - i * 0.48
    tecido_dobrado(f"Roupa_{i + 1}_Camiseta", c1, 0.30, 0.26, 0.05, O + Vector((cx - 0.12, y, 0.50)), 8 * (i - 1))
    tecido_dobrado(f"Roupa_{i + 1}_Bermuda", c2, 0.26, 0.24, 0.05, O + Vector((cx + 0.20, y, 0.50)), -6 * (i - 1))

# guarda-roupa ao lado da porta, com o espelho na porta (Espelho = rosto e cabelo)
gx, gy = 0.55, LY - 0.30
caixa("GuardaRoupa", (1.0, 0.55, 1.9), O + Vector((gx + 0.05, gy, 0)), m_madeira_esc, 0.01)
caixa("GuardaRoupa_Divisao", (0.01, 0.56, 1.86), O + Vector((gx + 0.05, gy - 0.003, 0.02)), m_madeira)
caixa("Espelho", (0.40, 0.012, 1.25), O + Vector((gx + 0.30, gy - 0.28, 0.45)), m_espelho)
caixa("Espelho_Moldura", (0.46, 0.008, 1.31), O + Vector((gx + 0.30, gy - 0.276, 0.42)), m_madeira)
for k, dx in enumerate((-0.07, 0.17)):
    cilindro(f"GuardaRoupa_Puxador{k}", 0.012, 0.12, O + Vector((gx + 0.05 + dx, gy - 0.29, 0.95)), m_espiral, (0, 0, 0), 12)

# mesinha embaixo da janela com o caderno escolar (Caderno = nome)
mx_, my_ = 1.6, LY - 0.30
caixa("Mesa_Tampo", (0.95, 0.50, 0.03), O + Vector((mx_, my_, 0.72)), m_madeira, 0.005)
for k, (dx, dy) in enumerate(((-0.43, -0.21), (0.43, -0.21), (-0.43, 0.21), (0.43, 0.21))):
    caixa(f"Mesa_Pe{k}", (0.04, 0.04, 0.72), O + Vector((mx_ + dx, my_ + dy, 0)), m_madeira)
caixa("Banquinho", (0.32, 0.32, 0.45), O + Vector((mx_, my_ - 0.55, 0)), m_madeira, 0.01)
cad = caixa("Caderno_Capa", (0.21, 0.29, 0.012), O + Vector((mx_ - 0.05, my_ - 0.04, 0.75)), m_capa, 0.002, (0, 0, -8))
caixa("Caderno_Folhas", (0.20, 0.28, 0.006), O + Vector((mx_ - 0.05, my_ - 0.04, 0.762)), m_papel, 0, (0, 0, -8))
for k in range(12):
    cilindro(f"Caderno_Espiral{k}", 0.006, 0.012, O + Vector((mx_ - 0.155 + 0.0, my_ - 0.17 + k * 0.022, 0.756)), m_espiral, (0, 90, -8), 8)
cilindro("Lapis", 0.004, 0.17, O + Vector((mx_ + 0.12, my_ - 0.05, 0.756)), mat_cor("Lapis_Amarelo", (0.95, 0.75, 0.1), 0.5), (0, 90, 20), 6)

# pipa pendurada na parede de cima da cama (lembra o que vem aí) e prateleira com bola
def pipa_parede(nome, pos, cor, larg=0.42, alt=0.55):
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in ((0, 0, alt / 2), (larg / 2, 0, alt * 0.11), (0, 0, -alt / 2), (-larg / 2, 0, alt * 0.11))]
    bm.faces.new(vs)
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nome, me)
    COL.objects.link(o)
    o.location = pos
    me.materials.append(mat_cor(f"Papel_{nome}", cor, 0.7))
    sol = o.modifiers.new("espessura", "SOLIDIFY")
    sol.thickness = 0.004
    return o

pipa_parede("Pipa_Parede", O + Vector((LX - 0.015, cy, 1.55)), (0.95, 0.35, 0.15)).rotation_euler = (0, 0, math.radians(90))
caixa("Prateleira", (0.70, 0.20, 0.025), O + Vector((LX - 0.11, 0.55, 1.45)), m_madeira, 0.004, (0, 0, 90))
b = bpy.data.objects.new("Bola", bpy.data.meshes.new("Bola"))
bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=0.11); bm.to_mesh(b.data); bm.free()
COL.objects.link(b); b.location = O + Vector((LX - 0.12, 0.45, 1.585)); b.data.materials.append(mat_cor("Bola_Couro", (0.95, 0.95, 0.92), 0.5))
for p in b.data.polygons: p.use_smooth = True
cilindro("Lampada_Teto", 0.04, 0.1, O + Vector((LX / 2, LY / 2, H - 0.10)), m_lampada)
cilindro("Fio_Teto", 0.004, 0.10, O + Vector((LX / 2, LY / 2, H - 0.10 + 0.1)), m_espiral, (0, 0, 0), 6)

# ======================================================================= QUARTO DO ADULTO (presente)
COL = colecao("Quarto_Adulto")
AX, AY = 3.4, 3.8
O = Vector((6.0, 0, 0))

m_laminado = mat_tex("Piso_Laminado", "madeira", "madeira", 0.8, tinta=(0.75, 0.62, 0.50))
m_parede_a = mat_tex("Parede_Cinza", "concreto", "concreto", 0.6, tinta=(0.72, 0.74, 0.78))
m_rodape_a = mat_cor("Rodape_Branco", (0.9, 0.9, 0.88), 0.5)
m_lencol_a = mat_cor("Lencol_Cinza", (0.28, 0.29, 0.32), 0.95)
m_preto = mat_cor("Plastico_Preto", (0.03, 0.03, 0.035), 0.35)
m_tela = mat_cor("Tela_Notificacao", (0.55, 0.75, 1.0), 0.2, 0, (0.55, 0.75, 1.0), 3.0)
m_papelao = mat_cor("Papelao", (0.62, 0.45, 0.28), 0.85)
m_foto = mat_cor("Foto_Desbotada", (0.82, 0.76, 0.62), 0.7)
m_dourado = mat_cor("Pipinha_Dourada", (1.0, 0.76, 0.25), 0.25, 1.0)
m_caneca = mat_cor("Caneca", (0.85, 0.85, 0.82), 0.3)
m_persiana = mat_cor("Persiana", (0.85, 0.84, 0.80), 0.5)

caixa("Piso", (AX, AY, 0.04), O + Vector((AX / 2, AY / 2, -0.04)), m_laminado)
caixa("Teto", (AX, AY, 0.06), O + Vector((AX / 2, AY / 2, 2.6)), m_teto)
parede_com_vaos("Parede_Fundo", AX + 2 * E, 2.6, E, O + Vector((AX / 2, AY + E / 2, 0)), 0, [(1.1, 2.4, 0.95, 2.15)], m_parede_a)
caixa("Parede_Frente", (AX + 2 * E, E, 2.6), O + Vector((AX / 2, -E / 2, 0)), m_parede_a)
parede_com_vaos("Parede_Porta", AY, 2.6, E, O + Vector((-E / 2, AY / 2, 0)), 90, [(0.35, 1.20, 0.0, 2.10)], m_parede_a)
caixa("Parede_Direita", (E, AY, 2.6), O + Vector((AX + E / 2, AY / 2, 0)), m_parede_a)
for n, t, p in (("Rodape_Fundo", (AX, 0.015, 0.08), (AX / 2, AY - 0.008, 0)), ("Rodape_Direita", (0.015, AY, 0.08), (AX - 0.008, AY / 2, 0))):
    caixa(n, t, O + Vector(p), m_rodape_a)
importar_glb(os.path.join(ASSETS, "Portas", "door_with_lock.glb"), "Porta", (0.85, 0.1, 2.1), O + Vector((-E / 2, 0.775, 0)), 90)
# janela com persiana (fim de tarde entrando pelas frestas)
for k in range(18):
    caixa(f"Persiana_Lamina{k:02d}", (1.32, 0.05, 0.008), O + Vector((1.75, AY - 0.05, 0.98 + k * 0.065)), m_persiana, 0, (-35, 0, 0))

# escrivaninha com notebook aberto e celular vibrando
ex, ey = 1.95, AY - 0.35
caixa("Escrivaninha", (1.30, 0.60, 0.03), O + Vector((ex, ey, 0.74)), m_madeira_esc, 0.004)
for k, (dx, dy) in enumerate(((-0.62, -0.27), (0.62, -0.27), (-0.62, 0.27), (0.62, 0.27))):
    caixa(f"Escrivaninha_Pe{k}", (0.035, 0.035, 0.74), O + Vector((ex + dx, ey + dy, 0)), m_preto)
caixa("Notebook_Base", (0.34, 0.24, 0.018), O + Vector((ex - 0.15, ey - 0.05, 0.77)), m_preto, 0.004)
caixa("Notebook_Tela", (0.34, 0.012, 0.23), O + Vector((ex - 0.15, ey + 0.07, 0.785)), m_preto, 0.003, (-12, 0, 0))
caixa("Notebook_Brilho", (0.31, 0.002, 0.20), O + Vector((ex - 0.15, ey + 0.062, 0.80)), m_tela, 0, (-12, 0, 0))
caixa("Celular", (0.075, 0.155, 0.009), O + Vector((ex + 0.32, ey - 0.12, 0.77)), m_preto, 0.003, (0, 0, 14))
caixa("Celular_Notificacao", (0.068, 0.145, 0.001), O + Vector((ex + 0.32, ey - 0.12, 0.779)), m_tela, 0, (0, 0, 14))
cilindro("Caneca", 0.04, 0.10, O + Vector((ex + 0.50, ey + 0.10, 0.77)), m_caneca)
caixa("Papeis", (0.21, 0.29, 0.02), O + Vector((ex + 0.10, ey + 0.05, 0.77)), m_papel, 0, (0, 0, -5))
caixa("Cadeira_Assento", (0.46, 0.46, 0.06), O + Vector((ex - 0.10, ey - 0.62, 0.44)), m_preto, 0.02)
caixa("Cadeira_Encosto", (0.44, 0.05, 0.50), O + Vector((ex - 0.10, ey - 0.84, 0.52)), m_preto, 0.02, (-8, 0, 0))
cilindro("Cadeira_Coluna", 0.03, 0.44, O + Vector((ex - 0.10, ey - 0.62, 0)), m_espiral)

# cama desfeita na parede direita
bx, by = AX - 0.75, 1.30
caixa("Cama_Base", (1.40, 1.95, 0.35), O + Vector((bx, by, 0)), m_preto, 0.02)
caixa("Cama_Colchao", (1.36, 1.90, 0.18), O + Vector((bx, by, 0.35)), m_colchao, 0.04)
caixa("Cama_Edredom", (1.30, 1.10, 0.07), O + Vector((bx - 0.05, by - 0.30, 0.52)), m_lencol_a, 0.05, (0, 4, 9))
for k, dx in enumerate((-0.33, 0.33)):
    caixa(f"Cama_Travesseiro{k}", (0.55, 0.34, 0.12), O + Vector((bx + dx, by + 0.74, 0.52)), m_lencol_a, 0.05)

# armário aberto no canto (de onde saiu a caixa) e a CAIXA DA INFÂNCIA no chão
caixa("Armario", (1.10, 0.58, 2.10), O + Vector((0.70, AY - 0.31, 0)), m_parede_a, 0.01)
caixa("Armario_Porta_Aberta", (0.55, 0.025, 2.0), O + Vector((0.43, AY - 0.82, 0.05)), m_rodape_a, 0.004, (0, 0, 70))
cxx, cxy = 1.25, 1.75
caixa("Caixa_Fundo", (0.50, 0.38, 0.015), O + Vector((cxx, cxy, 0)), m_papelao)
for n, t, p in (("Caixa_Lado_A", (0.50, 0.012, 0.28), (0, -0.19, 0)), ("Caixa_Lado_B", (0.50, 0.012, 0.28), (0, 0.19, 0)),
                ("Caixa_Lado_C", (0.012, 0.38, 0.28), (-0.25, 0, 0)), ("Caixa_Lado_D", (0.012, 0.38, 0.28), (0.25, 0, 0))):
    caixa(n, t, O + Vector((cxx + p[0], cxy + p[1], 0)), m_papelao)
caixa("Caixa_Aba_A", (0.50, 0.19, 0.008), O + Vector((cxx, cxy - 0.19 - 0.09, 0.28)), m_papelao, 0, (-35, 0, 0))
caixa("Caixa_Aba_B", (0.50, 0.19, 0.008), O + Vector((cxx, cxy + 0.19 + 0.09, 0.28)), m_papelao, 0, (35, 0, 0))
# dentro da caixa: papel de seda colorido, fotos, pipinha dourada, carretel riscado
for k, cor in enumerate(((0.95, 0.25, 0.30), (0.20, 0.55, 0.95), (0.98, 0.85, 0.20), (0.30, 0.80, 0.40))):
    caixa(f"Papel_Seda_{k}", (0.40, 0.28, 0.004), O + Vector((cxx - 0.02 + k * 0.01, cxy, 0.02 + k * 0.006)), mat_cor(f"Seda_{k}", cor, 0.8), 0, (0, 0, k * 11 - 15))
for k in range(4):
    caixa(f"Foto_{k}", (0.10, 0.15, 0.002), O + Vector((cxx + 0.10 + k * 0.012, cxy - 0.05, 0.05 + k * 0.003)), m_foto, 0, (0, 0, 20 - k * 13))
# a FOTO da equipe fica fora da caixa, no chão ao lado (objeto de interação)
caixa("Foto_Equipe", (0.15, 0.10, 0.002), O + Vector((cxx + 0.45, cxy - 0.25, 0.0)), m_foto, 0, (0, 0, -12))
cilindro("Pipinha_Base", 0.035, 0.03, O + Vector((cxx - 0.14, cxy + 0.08, 0.04)), m_dourado)
pd = pipa_parede("Pipinha_Dourada", O + Vector((cxx - 0.14, cxy + 0.08, 0.13)), (1.0, 0.76, 0.25), 0.11, 0.15)
cilindro("Pipinha_Haste", 0.004, 0.06, O + Vector((cxx - 0.14, cxy + 0.08, 0.03)), m_dourado, (0, 0, 0), 8)
pd.data.materials[0] = m_dourado
cilindro("Carretel_Riscado", 0.058, 0.012, O + Vector((cxx - 0.05, cxy - 0.42, 0.0)), m_madeira_esc, (0, 0, 0), 28)
cilindro("Carretel_Linha", 0.046, 0.066, O + Vector((cxx - 0.05, cxy - 0.42, 0.012)), mat_cor("Linha_Antiga", (0.88, 0.84, 0.74), 0.8), (0, 0, 0), 28)
cilindro("Carretel_Aba", 0.058, 0.012, O + Vector((cxx - 0.05, cxy - 0.42, 0.078)), m_madeira_esc, (0, 0, 0), 28)
cilindro("Luminaria_Teto", 0.18, 0.04, O + Vector((AX / 2, AY / 2, 2.56)), m_lampada)

# ------------------------------------------------------------------ luz para ver no viewport (não vai para o Unity)
if not bpy.data.objects.get("Sol_Preview"):
    s = bpy.data.objects.new("Sol_Preview", bpy.data.lights.new("Sol_Preview", "SUN"))
    bpy.context.scene.collection.objects.link(s)
    s.rotation_euler = (math.radians(50), 0, math.radians(200))
    s.data.energy = 3.0

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
print("ok", len(bpy.data.collections["Quarto_Crianca"].objects), "objetos criança;", len(bpy.data.collections["Quarto_Adulto"].objects), "objetos adulto ->", SAIDA)
