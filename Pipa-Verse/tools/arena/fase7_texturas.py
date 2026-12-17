# FASE 7 — texturas realistas: UV por projeção de caixa em coordenadas de mundo (escala real por material, gravada na UV
# para exportar igual ao Unity) + materiais PBR com as texturas do projeto (Assets/PipaVerse/Texturas, cópia em Arena Relo/texturas):
# cor (tingida), normal e rugosidade. Assets reaproveitados (palmeira, plantas, postes, portas, janelas) ficam com o material deles.
import bpy, bmesh, os, json
PASTA = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Arena Relo\texturas"
MED = json.load(open(os.path.join(PASTA, "medias.json")))
# material: (textura, metros por repetição, tinta RGB multiplicada, rugosidade extra, metálico, força da normal)
REAL = {
    "concreto":          ("concreto", 4.0, (1.68, 1.58, 1.40), None, 0.0, 0.8),
    "concreto_escuro":   ("concreto", 4.0, (1.30, 1.24, 1.12), None, 0.0, 0.8),
    "piso_bege":         ("laje", 3.0, (0.97, 0.84, 0.64), None, 0.0, 0.6),
    "piso_claro":        ("pedra_calcada", 2.5, (1.02, 0.98, 0.90), None, 0.0, 0.6),
    "piso_laranja":      ("pedra_calcada", 2.0, (0.98, 0.52, 0.30), None, 0.0, 0.6),
    "calcada":           ("pedra_calcada", 2.5, (0.90, 0.86, 0.78), None, 0.0, 0.7),
    "grama":             ("grama", 3.0, (1.40, 1.45, 1.10), None, 0.0, 0.5),
    "terra":             ("terra", 4.0, (1.0, 1.0, 1.0), None, 0.0, 0.7),
    "asfalto":           ("asfalto", 6.0, (1.0, 1.0, 1.0), None, 0.0, 0.7),
    "madeira":           ("madeira", 2.0, (1.25, 1.05, 0.85), None, 0.0, 0.8),
    "caixa":             ("madeira", 1.0, (1.45, 1.20, 0.90), None, 0.0, 0.6),
    "aco":               ("metal_pintado", 1.5, (0.75, 0.78, 0.85), None, 0.5, 0.5),
    "ferro":             ("metal_pintado", 1.0, (0.32, 0.33, 0.35), None, 0.6, 0.5),
    "vergalhao_pintado": ("metal_pintado", 1.0, (0.26, 0.27, 0.29), None, 0.6, 0.5),
    "grade_azul":        ("metal_pintado", 1.0, (0.45, 0.95, 1.35), None, 0.4, 0.5),
    "telha_laranja":     ("telha_ceramica", 2.0, (1.10, 1.05, 1.00), None, 0.0, 1.0),
    "telha_cinza":       ("telha_metal", 2.0, (0.95, 0.97, 1.00), None, 0.4, 1.0),
    "parede_amarela":    ("reboco_pintado", 3.0, (1.32, 1.00, 0.30), None, 0.0, 0.6),
    "parede_laranja":    ("reboco_pintado", 3.0, (1.30, 0.70, 0.25), None, 0.0, 0.6),
    "mural_verde":       ("reboco", 3.0, (0.30, 0.85, 0.55), None, 0.0, 0.5),
    "mural_amarelo":     ("reboco", 3.0, (1.15, 0.95, 0.22), None, 0.0, 0.5),
    "mural_laranja":     ("reboco", 3.0, (1.12, 0.60, 0.20), None, 0.0, 0.5),
    "mural_azul":        ("reboco", 3.0, (0.28, 0.65, 1.02), None, 0.0, 0.5),
    "mural_claro":       ("reboco", 3.0, (1.05, 1.02, 0.92), None, 0.0, 0.5),
    "branco":            ("reboco", 3.0, (1.08, 1.08, 1.06), None, 0.0, 0.4),
}
PLASTICO = {"assento_amarelo", "assento_azul", "assento_laranja"}
ASSET_MALHAS = ("PalmeiraAsset", "PlantaGLB_", "PosteGLB_", "AbGLB_", "Mata_", "palmeira")
COLECOES = ["00_Chao", "01_Arquibancadas", "02_Plataformas", "03_Entrada", "04_Fundo", "05_Patio_Equipes", "06_Apoio", "07_Ruas", "08_Muros", "09_Paisagismo", "10_Mobiliario"]


def img(nome, cor=True):
    caminho = os.path.join(PASTA, nome)
    if not os.path.exists(caminho): return None
    im = bpy.data.images.load(caminho, check_existing=True); im.reload()
    if not cor: im.colorspace_settings.name = 'Non-Color'
    return im


def montar(m, base, tinta, metal, forca):
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); out.location = (500, 0)
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled'); bsdf.location = (200, 0)
    nt.links.new(bsdf.outputs['BSDF'], out.inputs['Surface'])
    uv = nt.nodes.new('ShaderNodeUVMap'); uv.uv_map = "UVMap"; uv.location = (-900, 0)
    tc = nt.nodes.new('ShaderNodeTexImage'); tc.image = img(base + "_cor.jpg"); tc.location = (-600, 250)
    nt.links.new(uv.outputs['UV'], tc.inputs['Vector'])
    mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.location = (-250, 250)
    mix.inputs[0].default_value = 1.0
    nt.links.new(tc.outputs['Color'], mix.inputs[6]); mix.inputs[7].default_value = (*tinta, 1.0)
    nt.links.new(mix.outputs[2], bsdf.inputs['Base Color'])
    r = img(base + "_rugosidade.jpg", False)
    if r:
        tr = nt.nodes.new('ShaderNodeTexImage'); tr.image = r; tr.location = (-600, -50)
        nt.links.new(uv.outputs['UV'], tr.inputs['Vector']); nt.links.new(tr.outputs['Color'], bsdf.inputs['Roughness'])
    else:
        bsdf.inputs['Roughness'].default_value = 0.8
    n = img(base + "_normal.jpg", False)
    if n:
        tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = n; tn.location = (-600, -350)
        nm = nt.nodes.new('ShaderNodeNormalMap'); nm.location = (-250, -350); nm.inputs['Strength'].default_value = forca
        nt.links.new(uv.outputs['UV'], tn.inputs['Vector']); nt.links.new(tn.outputs['Color'], nm.inputs['Color'])
        nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    bsdf.inputs['Metallic'].default_value = metal
    md = MED.get(base, [0.6, 0.6, 0.6])
    m.diffuse_color = (min(1, md[0] * tinta[0]), min(1, md[1] * tinta[1]), min(1, md[2] * tinta[2]), 1)
    m["textura_real"] = base


# ---- materiais
for nome, (base, tile, tinta, rug, metal, forca) in REAL.items():
    m = bpy.data.materials.get(nome)
    if m: montar(m, base, tinta, metal, forca); m["metros_por_repeticao"] = tile
for nome in PLASTICO:
    m = bpy.data.materials.get(nome)
    if m:
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf: bsdf.inputs['Roughness'].default_value = 0.38; bsdf.inputs['Specular IOR Level'].default_value = 0.5
TILE = {n: v[1] for n, v in REAL.items()}

# ---- UVs em metros de mundo / tile do material de cada face
nobj = 0; nfaces = 0
for cn in COLECOES:
    c = bpy.data.collections.get(cn)
    if not c: continue
    for o in c.all_objects:
        if o.type != 'MESH' or o.data.name.startswith(ASSET_MALHAS) or o.data.users > 1: continue
        me = o.data; mw = o.matrix_world
        tiles = [TILE.get(m.name if m else "", 3.0) for m in me.materials] or [3.0]
        bm = bmesh.new(); bm.from_mesh(me)
        uvl = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
        rot = mw.to_3x3()
        for f in bm.faces:
            t = tiles[f.material_index] if f.material_index < len(tiles) else 3.0
            nrm = (rot @ f.normal); ax, ay, az = abs(nrm.x), abs(nrm.y), abs(nrm.z)
            for l in f.loops:
                p = mw @ l.vert.co
                if az >= ax and az >= ay: u, v = p.x, p.y
                elif ax >= ay: u, v = (p.y if nrm.x > 0 else -p.y), p.z
                else: u, v = (-p.x if nrm.y > 0 else p.x), p.z
                l[uvl].uv = (u / t, v / t)
            nfaces += 1
        bm.to_mesh(me); bm.free()
        if "UVMap" in me.uv_layers: me.uv_layers.active = me.uv_layers["UVMap"]
        nobj += 1
print("materiais realistas", sum(1 for n in REAL if bpy.data.materials.get(n)), "objetos com UV", nobj, "faces", nfaces)
