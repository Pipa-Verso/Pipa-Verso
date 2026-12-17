# ---------------------------------------------------------------- árvores dos assets (Elementos Cenario/Arvores)
ARV_N = [0]
def planta_arvore(tipo, x, y, c):
    """palmeira -> ArvGLB_palmeira; árvore -> ArvGLB_folhas ou ArvGLB_copa (malhas únicas, base em z=0)."""
    if tipo == "palmeira": me = bpy.data.meshes.get("ArvGLB_palmeira")
    else: me = bpy.data.meshes.get(random.choice(["ArvGLB_folhas", "ArvGLB_copa"]))
    if me is None: return None
    ARV_N[0] += 1
    ob = bpy.data.objects.new(f"{'Palmeira' if tipo == 'palmeira' else 'Arvore'}_{ARV_N[0]:03d}", me)
    s = random.uniform(0.85, 1.15)
    ob.location = (x, y, ALT_CALCADA); ob.rotation_euler = (0, 0, random.uniform(0, 6.28)); ob.scale = (s, s, s)
    c.objects.link(ob); marca(ocup, x - 0.4, x + 0.4, y - 0.4, y + 0.4)
    return ob

# ---------------------------------------------------------------- texturas realistas (PBR do próprio Unity: Assets/PipaVerse/Texturas)
TEX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Texturas"
# material -> (textura, tamanho do ladrilho em m, tinta? (multiplica a cor pela textura), rugosidade fixa se não tiver mapa)
TEX_MAT = {
    "Asfalto": ("asfalto", 6.0, False), "Terreno": ("grama", 4.0, False), "Calcada_mosaico": ("pedra_calcada", 2.5, False),
    "Meio_fio": ("concreto", 1.5, False), "Grama_canteiro": ("grama", 3.0, False),
    "Laje_cobertura": ("laje", 3.0, True), "Concreto_claro": ("muro", 3.0, True), "Telha_laranja": ("telha_ceramica", 2.0, False),
    "Porta_madeira": ("madeira", 1.5, False), "Esquadria": ("laje", 1.0, True), "Esquadria_escura": ("metal_pintado", 1.0, True),
    "Metal_grade": ("metal_pintado", 1.0, True), "Cupula_laranja": ("telha_ceramica", 1.5, True), "Faixa_verde_torre": ("metal_pintado", 2.0, True),
    "Parede_torre_cinza": ("reboco", 3.0, True), "Parede_torre_bege": ("reboco", 3.0, True),
    "Piso_madeira": ("madeira", 1.2, False), "Piso_porcelanato": ("porcelanato", 1.2, False), "Piso_xadrez": ("piso_xadrez", 1.6, False),
    "Piso_cimento": ("concreto", 2.0, True), "Tatame": ("piso_loja", 2.0, True), "Caixa_dagua": ("metal_pintado", 1.0, True),
}
for i in range(10): TEX_MAT[f"Parede_{i}"] = ("reboco", 3.0, True)
EXT = {"porcelanato": ".png"}

def img(nome, cor=True):
    for ext in (EXT.get(nome, ".jpg"), ".png", ".jpg"):
        p = os.path.join(TEX, f"{nome}_{'cor' if cor else ''}{ext}") if cor else None
        if p and os.path.exists(p): break
    return p

def carrega(caminho, cor):
    if not caminho or not os.path.exists(caminho): return None
    im = bpy.data.images.load(caminho, check_existing=True)
    if not cor: im.colorspace_settings.name = 'Non-Color'
    return im

def material_pbr(m, base, tile, tinta):
    """Monta Principled com cor (× tinta), normal e rugosidade. Mantém m.diffuse_color e grava m['tile'] (m) e m['textura']."""
    cor = carrega(os.path.join(TEX, f"{base}_cor{EXT.get(base, '.jpg')}"), True)
    if cor is None: print("sem textura", base); return
    nor = carrega(os.path.join(TEX, f"{base}_normal{EXT.get(base, '.jpg')}"), False)
    rug = carrega(os.path.join(TEX, f"{base}_rugosidade{EXT.get(base, '.jpg')}"), False)
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (600, 0)
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); bs.location = (300, 0)
    nt.links.new(bs.outputs[0], out.inputs[0])
    uv = nt.nodes.new("ShaderNodeUVMap"); uv.location = (-700, 0)
    tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = cor; tc.location = (-400, 200); nt.links.new(uv.outputs[0], tc.inputs[0])
    tint = tuple(m.diffuse_color[:3])
    if tinta:
        # tinta = cor desejada / cor média da textura (limitada a 1, como no URP)
        media = TEX_MEDIA.get(base, 0.8)
        t3 = tuple(min(1.0, c / media) for c in tint)
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.location = (0, 200)
        mix.inputs[0].default_value = 1.0
        nt.links.new(tc.outputs[0], mix.inputs[6]); mix.inputs[7].default_value = (*t3, 1)
        nt.links.new(mix.outputs[2], bs.inputs["Base Color"])
        m["tinta"] = list(t3)
    else:
        nt.links.new(tc.outputs[0], bs.inputs["Base Color"])
    if nor:
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nor; tn.location = (-400, -350); nt.links.new(uv.outputs[0], tn.inputs[0])
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.location = (0, -350); nt.links.new(tn.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], bs.inputs["Normal"])
    if rug:
        tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = rug; tr.location = (-400, -50); nt.links.new(uv.outputs[0], tr.inputs[0])
        nt.links.new(tr.outputs[0], bs.inputs["Roughness"])
    else:
        bs.inputs["Roughness"].default_value = m.roughness
    bs.inputs["Metallic"].default_value = m.metallic
    m["tile"] = tile; m["textura"] = base

TEX_MEDIA = {}
def media_textura(base):
    """Cor média (cinza) da textura, lida de uma versão reduzida."""
    p = os.path.join(TEX, f"{base}_cor{EXT.get(base, '.jpg')}")
    im = bpy.data.images.load(p, check_existing=True)
    t = im.copy(); t.scale(32, 32)
    px = np.empty(32 * 32 * 4, np.float32); t.pixels.foreach_get(px); bpy.data.images.remove(t)
    return float(px.reshape(-1, 4)[:, :3].mean())

def vidro(m, rough=0.04, alpha=1.0):
    nt = m.node_tree; bs = nt.nodes.get("Principled BSDF") or [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    bs.inputs["Roughness"].default_value = rough; bs.inputs["Metallic"].default_value = 0.0
    bs.inputs["Specular IOR Level"].default_value = 0.8 if "Specular IOR Level" in bs.inputs else 0.5
    if "Coat Weight" in bs.inputs: bs.inputs["Coat Weight"].default_value = 0.4
    if alpha < 1:
        bs.inputs["Alpha"].default_value = alpha; m.surface_render_method = 'BLENDED'; m.use_backface_culling = False

def uv_metros(ob):
    """UV por projeção de cubo em metros (espaço do objeto), dividida pelo ladrilho do material da face."""
    me = ob.data
    if not me.polygons: return
    mats = me.materials
    tiles = np.array([(m.get("tile", 0.0) if m else 0.0) for m in mats] or [0.0], np.float32)
    if not tiles.any(): return
    nv = len(me.vertices); co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    np_ = len(me.polygons)
    nor = np.empty(np_ * 3, np.float32); me.polygons.foreach_get("normal", nor); nor = np.abs(nor.reshape(-1, 3))
    ls = np.empty(np_, np.int32); me.polygons.foreach_get("loop_start", ls)
    lt = np.empty(np_, np.int32); me.polygons.foreach_get("loop_total", lt)
    mi = np.empty(np_, np.int32); me.polygons.foreach_get("material_index", mi)
    nl = len(me.loops); lv = np.empty(nl, np.int32); me.loops.foreach_get("vertex_index", lv)
    eixo = np.argmax(nor, 1)                         # 0: x dominante, 1: y, 2: z
    poly_de_loop = np.repeat(np.arange(np_), lt)
    e = eixo[poly_de_loop]; p = co[lv]
    t = tiles[np.clip(mi[poly_de_loop], 0, len(tiles) - 1)]; t[t == 0] = 1.0
    u = np.where(e == 0, p[:, 1], p[:, 0]); v = np.where(e == 2, p[:, 1], p[:, 2])
    uv = np.stack([u / t, v / t], 1).astype(np.float32).ravel()
    lay = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    lay.data.foreach_set("uv", uv)

def etapa_texturas():
    for nome, (base, tile, tinta) in TEX_MAT.items():
        m = bpy.data.materials.get(nome)
        if m is None: continue
        if tinta and base not in TEX_MEDIA: TEX_MEDIA[base] = media_textura(base)
        material_pbr(m, base, tile, tinta)
    for n in ("Vidro_janela", "Vidro_torre_escura", "Vidro_vitrine"): vidro(bpy.data.materials[n])
    vidro(bpy.data.materials["Vidro_vitrine_transp"], 0.02, 0.22)
    for n in ("Faixa_branca", "Faixa_amarela"):
        bs = bpy.data.materials[n].node_tree.nodes["Principled BSDF"]; bs.inputs["Roughness"].default_value = 0.7
    raiz = bpy.data.collections["Centro"]; n = 0
    for ob in raiz.all_objects:
        if ob.type == 'MESH' and ob.data.users == 1 and any(m and "tile" in m for m in ob.data.materials):
            uv_metros(ob); n += 1
    print("texturas aplicadas; objetos com UV em metros:", n)

def etapa_ceu():
    """Céu de referência (Texturas gratuitas/ceu) + sol, só para ver no Blender; não vai para o Unity."""
    w = bpy.data.worlds.get("Ceu_Centro") or bpy.data.worlds.new("Ceu_Centro"); w.use_nodes = True
    nt = w.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputWorld"); bg = nt.nodes.new("ShaderNodeBackground"); env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\ceu\kloofendal_48d_partly_cloudy_puresky.jpg", check_existing=True)
    nt.links.new(env.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], out.inputs[0]); bg.inputs[1].default_value = 1.0
    bpy.context.scene.world = w
    sol = bpy.data.objects.get("Sol_Centro")
    if sol is None:
        ld = bpy.data.lights.new("Sol_Centro", 'SUN'); sol = bpy.data.objects.new("Sol_Centro", ld); bpy.context.scene.collection.objects.link(sol)
    sol.data.energy = 3.5; sol.data.angle = 0.02; sol.rotation_euler = (math.radians(45), 0, math.radians(35))
    print("céu ok")
