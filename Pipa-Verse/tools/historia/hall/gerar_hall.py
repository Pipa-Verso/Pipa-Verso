# Exposição do Hall da Fama (Praça do Vento) — Capítulo 1, Missão 1.4 da Bíblia Mestra: "No Hall da Fama, Digo mostra
# pipas, fotografias e nomes de equipes antigas. Existe um espaço reservado ao vencedor do próximo Grande Rélo."
# Coordenadas = as do Praca_do_Vento.blend (salão principal do Hall: x −15..13, y 64..83,4, piso zf ≈ 0,29, pé-direito 4,2).
# No Unity: (x + 771, z, y + 40). Só a coleção Hall_Exposicao vai para o Unity; Hall_Referencia é a casca para ver no Blender.
import bpy, bmesh, math, os, random
from mathutils import Vector

SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\hall\Hall_Exposicao.blend"
TEXDIR = r"D:\Pipa Verse\Pipa-Verse\cenarios\hall\texturas"
PH = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\polyhaven"
os.makedirs(TEXDIR, exist_ok=True)
random.seed(11)

X0, X1, Y0, Y1, ESP = -15.0, 13.0, 64.0, 83.4, 0.25
ZF = 0.1 + 0.1875
H1 = 4.2
IX0, IX1, IY0, IY1 = X0 + ESP, X1 - ESP, Y0 + ESP, Y1 - ESP     # faces internas

bpy.ops.wm.read_homefile(use_empty=True)   # arquivo novo e limpo (a fila pode estar com outra cena aberta)
bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
for nome in ("Hall_Exposicao", "Hall_Referencia"):
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.all_objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)
for o in list(bpy.data.objects):
    if o.name in ("Cube", "Light", "Camera"):
        bpy.data.objects.remove(o, do_unlink=True)


def colecao(n):
    c = bpy.data.collections.new(n); bpy.context.scene.collection.children.link(c); return c


def mat(nome, cor, rug=0.5, met=0.0, emis=0.0, img=None, escala=1.0, normal_ph=None):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type not in ("BSDF_PRINCIPLED", "OUTPUT_MATERIAL"):
            nt.nodes.remove(n)
    b = nt.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = met
    if emis:
        b.inputs["Emission Color"].default_value = (*cor, 1); b.inputs["Emission Strength"].default_value = emis
    if img:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(img, check_existing=True)
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    if normal_ph:
        coord = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (escala,) * 3
        nt.links.new(coord.outputs["UV"], mp.inputs["Vector"])
        for arq, entrada, cor_ in (("cor.jpg", "Base Color", True), ("rugosidade.jpg", "Roughness", False)):
            p = os.path.join(PH, normal_ph, arq)
            if os.path.exists(p):
                t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p, check_existing=True)
                if not cor_: t.image.colorspace_settings.name = "Non-Color"
                nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], b.inputs[entrada])
        p = os.path.join(PH, normal_ph, "normal.jpg")
        if os.path.exists(p):
            t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p, check_existing=True); t.image.colorspace_settings.name = "Non-Color"
            nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
            nt.links.new(t.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    return m


def uv_caixa(me):
    bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.new("UV")
    for f in bm.faces:
        n = f.normal
        for l in f.loops:
            p = l.vert.co
            l[uv].uv = (p.x, p.y) if abs(n.z) >= max(abs(n.x), abs(n.y)) else ((p.y, p.z) if abs(n.x) >= abs(n.y) else (p.x, p.z))
    bm.to_mesh(me); bm.free()


COL = None


def caixa(nome, c0, c1, m, chanfro=0.0, uv_frente=False):
    """Caixa entre os cantos c0 e c1 (mundo). uv_frente: a face da frente recebe a imagem inteira (fotos, placas)."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); COL.objects.link(o)
    tam = Vector(c1) - Vector(c0); o.location = (Vector(c0) + Vector(c1)) / 2; o.scale = tam
    me.materials.append(m)
    if uv_frente:
        uvl = me.uv_layers.new(name="UV")
        for l in me.loops:
            v = me.vertices[l.vertex_index].co
            # placa na parede do fundo/lados: a imagem ocupa a face maior (x–z ou y–z)
            if tam.x >= tam.y:
                uvl.data[l.index].uv = (v.x + 0.5, v.z + 0.5)
            else:
                uvl.data[l.index].uv = (0.5 - v.y if c0[0] > 0 else v.y + 0.5, v.z + 0.5)
    else:
        bpy.context.view_layer.update(); uv_caixa(me)
    if chanfro:
        md = o.modifiers.new("chanfro", "BEVEL"); md.width = chanfro; md.segments = 2; md.limit_method = "ANGLE"
    return o


def pipa(nome, centro, normal, larg, alt, cor, rabiola=True, rot=0.0):
    """Pipa de papel de seda (losango com varetas e rabiola de laços), presa na parede com a face para `normal`."""
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in ((0, 0, alt * 0.62), (larg / 2, 0, alt * 0.12), (0, 0, -alt * 0.38), (-larg / 2, 0, alt * 0.12))]
    bm.faces.new(vs)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); COL.objects.link(o)
    me.materials.append(mat(f"Seda_{nome}", cor, 0.7))
    s = o.modifiers.new("espessura", "SOLIDIFY"); s.thickness = 0.004
    ang = math.atan2(normal[0], -normal[1]) if abs(normal[1]) > 1e-3 else (math.pi / 2 if normal[0] < 0 else -math.pi / 2)
    o.rotation_euler = (0, math.radians(rot), ang)
    o.location = centro
    varetas = mat("Vareta_Bambu", (0.62, 0.48, 0.28), 0.6)
    for k, (a, b) in enumerate((((0, -0.003, alt * 0.62), (0, -0.003, -alt * 0.38)), ((-larg / 2, -0.003, alt * 0.12), (larg / 2, -0.003, alt * 0.12)))):
        d = Vector(b) - Vector(a)
        bmv = bmesh.new(); bmesh.ops.create_cone(bmv, cap_ends=True, segments=6, radius1=0.004, radius2=0.004, depth=d.length)
        mv = bpy.data.meshes.new(f"{nome}_vareta{k}"); bmv.to_mesh(mv); bmv.free()
        v = bpy.data.objects.new(f"{nome}_vareta{k}", mv); COL.objects.link(v); mv.materials.append(varetas)
        v.parent = o; v.location = (Vector(a) + Vector(b)) / 2
        v.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    if rabiola:
        cores = [(0.95, 0.85, 0.2), (0.2, 0.55, 0.95), (0.95, 0.3, 0.3), (0.3, 0.8, 0.4)]
        for i in range(int(alt * 14)):
            bml = bmesh.new(); bmesh.ops.create_cube(bml, size=1.0)
            ml = bpy.data.meshes.new(f"{nome}_laco{i}"); bml.to_mesh(ml); bml.free()
            l = bpy.data.objects.new(f"{nome}_laco{i}", ml); COL.objects.link(l)
            ml.materials.append(mat(f"Laco_{i % 4}", cores[i % 4], 0.7))
            l.parent = o; l.scale = (0.07, 0.004, 0.03)
            l.location = (math.sin(i * 0.55) * 0.06 * min(1, i / 5), -0.006, -alt * 0.38 - 0.08 - i * 0.085)
            l.rotation_euler = (0, math.radians(25 * math.sin(i)), 0)
    return o


def texto(nome, frase, pos, tam, m, rot_z=0.0, normal_y=-1):
    cu = bpy.data.curves.new(nome, "FONT"); cu.body = frase; cu.size = tam; cu.extrude = 0.01; cu.align_x = "CENTER"; cu.align_y = "CENTER"
    f = bpy.data.fonts.get("Lilita") or (bpy.data.fonts.load(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Fontes\LilitaOne-Regular.ttf") if os.path.exists(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Fontes\LilitaOne-Regular.ttf") else None)
    if f: cu.font = f
    o = bpy.data.objects.new(nome, cu); COL.objects.link(o)
    o.data.materials.append(m)
    o.location = pos; o.rotation_euler = (math.radians(90), 0, math.radians(rot_z))
    # vira malha (o Unity não lê curva de texto)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    om = bpy.data.objects.new(nome, me); COL.objects.link(om); om.matrix_world = o.matrix_world
    bpy.data.objects.remove(o, do_unlink=True)
    return om


# fotografias e placas: geradas fora do Blender por imagens_hall.py (o Python do Blender não tem PIL)
def foto_equipe(arq, *a): return os.path.join(TEXDIR, arq)
def placa_img(arq, *a): return os.path.join(TEXDIR, arq)


# ======================================================================= referência (casca do salão, não vai ao Unity)
COL = colecao("Hall_Referencia")
m_par = mat("Ref_Parede", (0.95, 0.9, 0.82), 0.8)
m_piso = mat("Ref_Piso", (0.75, 0.72, 0.68), 0.6)
caixa("Ref_Piso", (X0, Y0, ZF - 0.05), (X1, Y1, ZF), m_piso)
caixa("Ref_Fundo", (X0, IY1, ZF), (X1, Y1, ZF + H1), m_par)
caixa("Ref_Oeste", (X0, Y0, ZF), (IX0, Y1, ZF + H1), m_par)
caixa("Ref_Leste", (IX1, Y0, ZF), (X1, Y1, ZF + H1), m_par)

# ======================================================================= exposição (vai ao Unity)
COL = colecao("Hall_Exposicao")
m_moldura = mat("Moldura_Madeira", (0.35, 0.22, 0.12), 0.45, normal_ph="dark_wood", escala=2.0)
m_ouro = mat("Ouro", (1.0, 0.76, 0.28), 0.25, 1.0)
m_vidro = mat("Vidro_Vitrine", (0.9, 0.95, 0.97), 0.03, 0.0)
bv = m_vidro.node_tree.nodes["Principled BSDF"]; bv.inputs["Transmission Weight"].default_value = 1.0; bv.inputs["Alpha"].default_value = 0.18
m_vidro.blend_method = "BLEND" if hasattr(m_vidro, "blend_method") else None
m_vidro.surface_render_method = "BLENDED" if hasattr(m_vidro, "surface_render_method") else None
m_pedestal = mat("Pedestal_Branco", (0.93, 0.92, 0.9), 0.4)
m_pedestal_mad = mat("Pedestal_Madeira", (0.4, 0.26, 0.14), 0.45, normal_ph="dark_wood", escala=2.0)
m_tapete = mat("Tapete_Vermelho", (0.55, 0.06, 0.06), 0.95, normal_ph="velour_velvet" if False else None)
m_spot = mat("Spot_Metal", (0.08, 0.08, 0.09), 0.35, 1.0)
m_luz = mat("Spot_Luz", (1.0, 0.92, 0.75), 0.2, 0.0, emis=4.0)
m_titulo = mat("Titulo_Laranja", (0.95, 0.5, 0.15), 0.4)
m_painel = mat("Painel_Azul", (0.13, 0.2, 0.36), 0.6)

# título na parede do fundo
yF = IY1 - 0.02
# painel de exposição cobrindo a parede do fundo atrás das fotos (as janelas do prédio apareciam entre as molduras)
m_painel_exp = mat("Painel_Exposicao", (0.55, 0.16, 0.12), 0.7)
caixa("Painel_Exposicao_Fundo", (IX0 + 0.3, yF - 0.004, ZF + 0.55), (IX1 - 0.3, yF, ZF + 3.0), m_painel_exp)
caixa("Painel_Exposicao_Friso", (IX0 + 0.3, yF - 0.012, ZF + 3.0), (IX1 - 0.3, yF, ZF + 3.04), m_ouro)
yF = yF - 0.005   # molduras, placas e título ficam na frente do painel (sem nada dentro de nada)
caixa("Painel_Titulo", (-9.0, yF - 0.04, ZF + 3.05), (7.0, yF, ZF + 3.95), m_painel)
texto("Titulo_Hall", "HALL DA FAMA · GRANDE RÉLO DE REELO CITY", (-1.0, yF - 0.06, ZF + 3.5), 0.42, m_titulo)

# campeões do Grande Rélo: foto + placa (nomes e anos = proposta, equipes fictícias)
campeoes = [("Os Ventania", 1998, (0.9, 0.2, 0.2)), ("Linha Fina da Vila", 2003, (0.95, 0.8, 0.15)), ("Céu de Lata", 2007, (0.2, 0.5, 0.9)),
            ("Rabiola Brava", 2011, (0.3, 0.75, 0.35)), ("Linha de Frente", 2019, (0.12, 0.12, 0.15)), ("Linha de Frente", 2021, (0.12, 0.12, 0.15)),
            ("Linha de Frente", 2023, (0.12, 0.12, 0.15))]
xs = [-12.6 + i * 3.25 for i in range(len(campeoes) + 1)]
for i, (nome, ano, cor) in enumerate(campeoes):
    x = xs[i]
    img = foto_equipe(f"foto_{i}.png", ano, tuple(int(c * 255) for c in cor), random.randint(4, 6), i + 3)
    caixa(f"Foto_Moldura_{i}", (x - 1.05, yF - 0.05, ZF + 1.45), (x + 1.05, yF, ZF + 2.95), m_moldura, 0.01)
    # fotografia da equipe: imagem foto_{i}.png quando existir (a pedir ao Eduardo); até lá, papel fotográfico envelhecido
    mf = mat(f"Foto_{i}", (1, 1, 1), 0.6, img=img) if os.path.exists(img) else mat(f"Foto_{i}", (0.86, 0.8, 0.68), 0.7)
    caixa(f"Foto_{i}", (x - 0.95, yF - 0.06, ZF + 1.55), (x + 0.95, yF - 0.05, ZF + 2.85), mf, uv_frente=True)
    pimg = placa_img(f"placa_{i}.png", [nome, f"Campeão do Grande Rélo · {ano}"])
    caixa(f"Placa_{i}", (x - 0.85, yF - 0.05, ZF + 1.0), (x + 0.85, yF, ZF + 1.36), mat(f"Placa_{i}", (1, 1, 1), 0.4, img=pimg), uv_frente=True)

# o ESPAÇO RESERVADO ao vencedor do próximo Grande Rélo: moldura vazia + placa (Missão 1.4; capítulo 11 coloca o nome)
x = xs[len(campeoes)]
caixa("Reservado_Moldura", (x - 1.05, yF - 0.05, ZF + 1.45), (x + 1.05, yF, ZF + 2.95), m_ouro, 0.01)
caixa("Reservado_Fundo", (x - 0.95, yF - 0.06, ZF + 1.55), (x + 0.95, yF - 0.05, ZF + 2.85), mat("Reservado_Vazio", (0.9, 0.88, 0.84), 0.8))
caixa("Reservado_Placa", (x - 0.85, yF - 0.05, ZF + 1.0), (x + 0.85, yF, ZF + 1.36),
      mat("Reservado_Placa", (1, 1, 1), 0.4, img=placa_img("placa_reservada.png", ["Próximo campeão", "Grande Rélo de Reelo City"], (70, 50, 20))), uv_frente=True)
o = bpy.data.objects.new("Ponto_Reservado", None); COL.objects.link(o); o.location = (x, yF - 0.8, ZF)    # onde o Digo para e aponta

# pipas antigas nas paredes laterais (alturas e cores variadas, com rabiola)
cores_pipas = [(0.95, 0.3, 0.25), (0.2, 0.55, 0.95), (0.98, 0.82, 0.2), (0.3, 0.75, 0.4), (0.6, 0.3, 0.8), (1.0, 0.55, 0.15)]
for lado, xw, nrm in (("Oeste", IX0 + 0.03, (1, 0, 0)), ("Leste", IX1 - 0.03, (-1, 0, 0))):
    for k, y in enumerate([65.4, 67.2, 69.0, 70.8, 72.6, 74.4, 76.2, 78.0, 79.8, 81.6]):
        if lado == "Leste" and min(abs(y - 68), abs(y - 73.5), abs(y - 79)) < 1.15:
            continue   # janelas da parede leste
        if lado == "Oeste" and abs(y - 73.0) < 1.2:
            continue   # porta para a ala oeste
        pipa(f"Pipa_{lado}_{k}", (xw, y, ZF + 2.75 + 0.35 * math.sin(k * 1.7)), nrm, 0.95, 1.3, cores_pipas[(k + (lado == "Leste") * 3) % 6], True, random.uniform(-14, 14))

# pedestais com as pipinhas douradas dos campeões (vitrines no meio do salão)
for i in range(4):
    x = -8.0 + i * 5.0; y = 74.0
    caixa(f"Pedestal_Base_{i}", (x - 0.48, y - 0.48, ZF), (x + 0.48, y + 0.48, ZF + 0.12), m_pedestal_mad, 0.015)
    caixa(f"Pedestal_{i}", (x - 0.4, y - 0.4, ZF + 0.12), (x + 0.4, y + 0.4, ZF + 0.97), m_pedestal, 0.01)
    caixa(f"Pedestal_Topo_{i}", (x - 0.46, y - 0.46, ZF + 0.97), (x + 0.46, y + 0.46, ZF + 1.05), m_pedestal_mad, 0.015)
    pl = caixa(f"Pedestal_Placa_{i}", (x - 0.22, y - 0.405, ZF + 0.62), (x + 0.22, y - 0.4, ZF + 0.78), m_ouro)
    caixa(f"Vitrine_{i}", (x - 0.36, y - 0.36, ZF + 1.05), (x + 0.36, y + 0.36, ZF + 1.75), m_vidro)
    pp = pipa(f"Pipinha_Dourada_{i}", (x, y, ZF + 1.38), (0, -1, 0), 0.22, 0.3, (1.0, 0.76, 0.28), False)
    pp.data.materials[0] = m_ouro

# bandeirolas das equipes campeãs penduradas no teto (cores das bandeiras)
for i, (nome, ano, cor) in enumerate(campeoes):
    x = -11.0 + i * 3.4
    o = caixa(f"Bandeirola_{i}", (x - 0.4, 70.0 - 0.01, ZF + 3.15), (x + 0.4, 70.0 + 0.01, ZF + 4.0), mat(f"Bandeirola_{i}", cor, 0.85))
    caixa(f"Bandeirola_Vara_{i}", (x - 0.5, 69.98, ZF + 4.0), (x + 0.5, 70.02, ZF + 4.05), m_moldura)
    caixa(f"Bandeirola_Fio_{i}", (x - 0.005, 69.995, ZF + 4.05), (x + 0.005, 70.005, ZF + H1), m_spot)
# tapete vermelho do vestíbulo até a parede dos campeões
caixa("Tapete", (-2.6, Y0 + 0.3, ZF), (0.6, IY1 - 1.2, ZF + 0.012), m_tapete)
# spots sobre cada fotografia (o do espaço reservado fica dourado)
for i, x in enumerate(xs):
    caixa(f"Spot_Braco_{i}", (x - 0.03, yF - 0.45, ZF + 3.0), (x + 0.03, yF, ZF + 3.04), m_spot)
    caixa(f"Spot_Corpo_{i}", (x - 0.08, yF - 0.55, ZF + 2.92), (x + 0.08, yF - 0.4, ZF + 3.06), m_spot, 0.01)
    caixa(f"Spot_Lente_{i}", (x - 0.06, yF - 0.56, ZF + 2.9), (x + 0.06, yF - 0.55, ZF + 2.96), m_luz)

# luz só para ver no Blender
if not bpy.data.objects.get("Sol_Preview"):
    s = bpy.data.objects.new("Sol_Preview", bpy.data.lights.new("Sol_Preview", "SUN")); bpy.context.scene.collection.objects.link(s)
    s.rotation_euler = (math.radians(45), 0, math.radians(160)); s.data.energy = 3.0

os.makedirs(os.path.dirname(SAIDA), exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
print("hall ok:", len(bpy.data.collections["Hall_Exposicao"].all_objects), "objetos ->", SAIDA)
