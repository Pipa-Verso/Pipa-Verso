# 18/10/2026: monta as PIPAS IMPERMEÁVEIS para o Eduardo aprovar no Blender (Pipa_Impermeavel.blend, cópia do Pipa_Formatos_APROVADO).
# Mesma malha das pipas aprovadas; só o material do papel (folhas + aba) muda. Texturas: texturas_impermeavel.py.
# Fila própria: tools/historia/cap2/pipa/impermeavel (bl.sh + blender_fila.py).
import bpy, math

RAIZ = "D:/Pipa Verse/Pipa-Verse"
TEX = RAIZ + "/cenarios/pipa_realista/tex_impermeavel"
SPAN = {"classica": (0.54, 0.64), "comprida": (0.48, 0.74), "raia": (0.54, 0.66)}      # (LARG + 2 cm, ALT + 2 cm)

def img(nome, cor=False):
    i = bpy.data.images.load(f"{TEX}/{nome}.png", check_existing=True)
    i.colorspace_settings.name = 'sRGB' if cor else 'Non-Color'
    return i
def lin(c): return (*(v ** 2.2 for v in c), 1.0)

def novo_mat(nome):
    m = bpy.data.materials.get(nome)
    if m: bpy.data.materials.remove(m)
    m = bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    return m, nt, nt.nodes, nt.links

def tex(nt, image, vetor, x, y):
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = image; t.location = (x, y); t.interpolation = 'Linear'
    nt.links.new(vetor, t.inputs["Vector"]); return t
def math_(nt, op, a, b, x=0, y=0):
    n = nt.nodes.new("ShaderNodeMath"); n.operation = op; n.location = (x, y)
    for k, v in ((0, a), (1, b)):
        if isinstance(v, (int, float)): n.inputs[k].default_value = v
        else: nt.links.new(v, n.inputs[k])
    return n.outputs[0]
def mixcor(nt, fac, a, b, modo='MIX'):
    n = nt.nodes.new("ShaderNodeMix"); n.data_type = 'RGBA'; n.blend_type = modo
    for k, v in (("Factor", fac),):
        if isinstance(v, (int, float)): n.inputs[0].default_value = v
        else: nt.links.new(v, n.inputs[0])
    for idx, v in ((6, a), (7, b)):
        if isinstance(v, tuple): n.inputs[idx].default_value = v
        else: nt.links.new(v, n.inputs[idx])
    return n.outputs[2]

# ------------------------------------------------------------------ (A) plástico liso
def mat_plastico(nome, formato, cor, opac, passa=None):
    m, nt, N, L = novo_mat(nome)
    uv = N.new("ShaderNodeTexCoord").outputs["UV"]
    borda = tex(nt, img(f"plastico_borda_{formato}"), uv, -900, 200)
    sep = N.new("ShaderNodeSeparateColor"); L.new(borda.outputs["Color"], sep.inputs[0])
    fita, rug = sep.outputs[0], sep.outputs[2]
    tn = tex(nt, img(f"plastico_normal_{formato}"), uv, -900, -200)
    nm = N.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 0.55; L.new(tn.outputs["Color"], nm.inputs["Color"])
    nrm = nm.outputs["Normal"]
    c = lin(cor)
    cor_corpo = mixcor(nt, fita, c, tuple(v * w for v, w in zip(c, (0.98, 0.97, 0.92, 1))))     # fita: leve amarelado
    # corpo: difuso fraco do plástico + luz atravessando (translúcido) + transparente (vê as varetas atrás)
    pr = N.new("ShaderNodeBsdfPrincipled"); L.new(cor_corpo, pr.inputs["Base Color"]); L.new(rug, pr.inputs["Roughness"])
    pr.inputs["Specular IOR Level"].default_value = 0.0; L.new(nrm, pr.inputs["Normal"])
    tr = N.new("ShaderNodeBsdfTranslucent"); L.new(cor_corpo, tr.inputs["Color"]); L.new(nrm, tr.inputs["Normal"])
    m1 = N.new("ShaderNodeMixShader"); m1.inputs[0].default_value = 0.5; L.new(pr.outputs[0], m1.inputs[1]); L.new(tr.outputs[0], m1.inputs[2])
    tp = N.new("ShaderNodeBsdfTransparent"); tp.inputs["Color"].default_value = (tuple(0.15 + 0.85 * v for v in c[:3]) if passa is None else (passa,) * 3) + (1,)
    op = math_(nt, 'ADD', fita, 0.0); op = math_(nt, 'MULTIPLY_ADD', fita, 0.18, opac) if False else math_(nt, 'ADD', math_(nt, 'MULTIPLY', fita, 0.06), opac)
    m2 = N.new("ShaderNodeMixShader"); L.new(op, m2.inputs[0]); L.new(tp.outputs[0], m2.inputs[1]); L.new(m1.outputs[0], m2.inputs[2])
    # reflexo do plástico liso por cima de tudo: Principled só com o especular (difuso preto), somado ao corpo
    es = N.new("ShaderNodeBsdfPrincipled"); es.inputs["Base Color"].default_value = (0, 0, 0, 1); es.inputs["IOR"].default_value = 1.50
    es.inputs["Specular IOR Level"].default_value = 0.5; L.new(math_(nt, 'MULTIPLY', rug, 0.8), es.inputs["Roughness"]); L.new(nrm, es.inputs["Normal"])
    m3 = N.new("ShaderNodeAddShader"); L.new(m2.outputs[0], m3.inputs[0]); L.new(es.outputs[0], m3.inputs[1])
    out = N.new("ShaderNodeOutputMaterial"); out.location = (900, 0); L.new(m3.outputs[0], out.inputs["Surface"])
    for k, v in (("surface_render_method", 'BLENDED'), ("use_transparent_shadow", True), ("use_backface_culling", False)):
        try: setattr(m, k, v)
        except Exception: pass
    return m

# ------------------------------------------------------------------ (B) tecido de guarda-chuva
def mat_tecido(nome, formato, cor, molhado=False):
    m, nt, N, L = novo_mat(nome)
    uv = N.new("ShaderNodeTexCoord").outputs["UV"]
    su, sv = SPAN[formato]
    mpt = N.new("ShaderNodeMapping"); mpt.inputs["Scale"].default_value = (su / 0.008, sv / 0.008, 1); L.new(uv, mpt.inputs["Vector"])
    trama = tex(nt, img("tecido_trama_cor"), mpt.outputs[0], -900, 400)
    altura = tex(nt, img("tecido_trama_altura"), mpt.outputs[0], -900, 100)
    borda = tex(nt, img(f"tecido_borda_{formato}"), uv, -900, -200)
    sep = N.new("ShaderNodeSeparateColor"); L.new(borda.outputs["Color"], sep.inputs[0])
    bainha, linha, costura = sep.outputs[0], sep.outputs[1], sep.outputs[2]
    tn = tex(nt, img(f"tecido_normal_{formato}"), uv, -900, -500)
    nm = N.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 0.6; L.new(tn.outputs["Color"], nm.inputs["Color"])
    bp = N.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = 0.30; bp.inputs["Distance"].default_value = 0.0002
    L.new(altura.outputs["Color"], bp.inputs["Height"]); L.new(nm.outputs["Normal"], bp.inputs["Normal"])
    nrm = bp.outputs["Normal"]
    c = lin(cor)
    tram = trama.outputs["Color"]
    base = mixcor(nt, 1.0, c, tram, 'MULTIPLY')
    base = mixcor(nt, math_(nt, 'MULTIPLY', math_(nt, 'MAXIMUM', bainha, costura), 0.08), base, (0, 0, 0, 1))   # dobra dupla, um pouco mais escura
    base = mixcor(nt, linha, base, tuple(min(1.0, v * 1.25 + 0.02) for v in c[:3]) + (1,))           # linha da costura (mesma cor, mais clara)
    rug = math_(nt, 'ADD', math_(nt, 'MULTIPLY', linha, 0.12), 0.36)
    pr = N.new("ShaderNodeBsdfPrincipled"); L.new(base, pr.inputs["Base Color"]); L.new(rug, pr.inputs["Roughness"]); L.new(nrm, pr.inputs["Normal"])
    pr.inputs["Specular IOR Level"].default_value = 0.55
    pr.inputs["Sheen Weight"].default_value = 0.45; pr.inputs["Sheen Roughness"].default_value = 0.35
    pr.inputs["Coat Weight"].default_value = 0.12; pr.inputs["Coat Roughness"].default_value = 0.30     # acabamento repelente (DWR)
    if molhado:
        su2, sv2 = su / 0.12, sv / 0.12
        mpg = N.new("ShaderNodeMapping"); mpg.inputs["Scale"].default_value = (su2, sv2, 1); L.new(uv, mpg.inputs["Vector"])
        gm = tex(nt, img("gotas_mascara"), mpg.outputs[0], -600, -800); gn = tex(nt, img("gotas_normal"), mpg.outputs[0], -600, -1100)
        gnm = N.new("ShaderNodeNormalMap"); gnm.inputs["Strength"].default_value = 1.0; L.new(gn.outputs["Color"], gnm.inputs["Color"])
        L.new(gm.outputs["Color"], pr.inputs["Coat Weight"]); pr.inputs["Coat Roughness"].default_value = 0.02
        pr.inputs["Coat IOR"].default_value = 1.33; L.new(gnm.outputs["Normal"], pr.inputs["Coat Normal"])
        bm = mixcor(nt, math_(nt, 'MULTIPLY', gm.outputs["Color"], 0.15), base, (0, 0, 0, 1))
        bm = mixcor(nt, 0.05, bm, (0, 0, 0, 1)); L.new(bm, pr.inputs["Base Color"])
    tr = N.new("ShaderNodeBsdfTranslucent"); L.new(base, tr.inputs["Color"]); L.new(nrm, tr.inputs["Normal"])
    mx = N.new("ShaderNodeMixShader")
    L.new(math_(nt, 'MULTIPLY', math_(nt, 'SUBTRACT', 1.0, math_(nt, 'MULTIPLY', math_(nt, 'MAXIMUM', bainha, costura), 0.5)), 0.28), mx.inputs[0])
    L.new(pr.outputs[0], mx.inputs[1]); L.new(tr.outputs[0], mx.inputs[2])
    out = N.new("ShaderNodeOutputMaterial"); out.location = (900, 0); L.new(mx.outputs[0], out.inputs["Surface"])
    try: m.use_backface_culling = False
    except Exception: pass
    return m

# ------------------------------------------------------------------ cópias das pipas aprovadas (mesma malha)
def copiar(origem, novo, x, mats):
    col = bpy.data.collections.get(novo)
    if col:                                   # já montada: só troca o material (a malha é a mesma)
        for o in col.objects:
            if "_papel" in o.name or "_aba_" in o.name:
                for k, mm in enumerate(mats): o.data.materials[k] = mm
        return col
    src = bpy.data.collections[origem]
    if True:
        col = bpy.data.collections.new(novo); bpy.context.scene.collection.children.link(col)
    for o in src.objects:
        o2 = o.copy(); o2.name = novo + o.name[len(origem):]
        if "_papel" in o.name or "_aba_" in o.name:
            o2.data = o.data.copy()
            for k, mm in enumerate(mats): o2.data.materials[k] = mm
        o2.location.x = x
        col.objects.link(o2)
    return col

VERM, AMAR, AZUL, VERDE, FUME = (0.80, 0.07, 0.06), (0.97, 0.78, 0.08), (0.06, 0.25, 0.78), (0.12, 0.58, 0.22), (0.30, 0.30, 0.32)
PL = [("Plastico_vermelho", "Classica_fina", "classica", VERM, 0.62),
      ("Plastico_azul", "Comprida_fina", "comprida", AZUL, 0.62),
      ("Plastico_amarelo", "Raia_fina", "raia", AMAR, 0.62),
      ("Plastico_fume", "Classica_grossa", "classica", FUME, 0.32)]
TE = [("Tecido_vermelho", "Classica_fina", "classica", VERM, VERM, False),
      ("Tecido_azul", "Comprida_grossa", "comprida", AZUL, AZUL, False),
      ("Tecido_bicolor", "Raia_grossa", "raia", VERM, AMAR, False),
      ("Tecido_verde", "Classica_grossa", "classica", VERDE, VERDE, False),
      ("Tecido_azul_molhada", "Classica_fina", "classica", AZUL, AZUL, True)]
X_PAPEL = -4.35
XP = [-3.10, -2.35, -1.60, -0.85]
XT = [0.45, 1.20, 1.95, 2.70, 3.45]
# a dobra por trás da linha, no plástico, é a FITA ADESIVA transparente (enrolada na linha): quase incolor, brilhante
FITA = mat_plastico("Imperm_fita_adesiva", "classica", (0.97, 0.95, 0.86), 0.10, passa=0.92)
FITA.surface_render_method = 'DITHERED'      # fica na passada com profundidade: o plástico (BLENDED) é desenhado por cima, na ordem certa
for (nome, src, f, cor, opac), x in zip(PL, XP):
    m = mat_plastico("Imperm_" + nome, f, cor, opac, passa=0.55 if nome.endswith("fume") else None); col = copiar(src, nome, x, (m, m))
    for o in col.objects:
        if "_aba_" in o.name:
            for k in range(len(o.data.materials)): o.data.materials[k] = FITA
    print(nome, "ok")
for (nome, src, f, c1, c2, mol), x in zip(TE, XT):
    m1 = mat_tecido("Imperm_" + nome + "_cima", f, c1, mol)
    m2 = m1 if c2 == c1 else mat_tecido("Imperm_" + nome + "_baixo", f, c2, mol)
    copiar(src, nome, x, (m1, m2)); print(nome, "ok")

# papel original (referência) fica; o resto das pipas de formato e as etapas saem DESTE arquivo (o _APROVADO_ fica intacto)
for c in list(bpy.data.collections):
    if c.name in ("Classica_grossa", "Comprida_fina", "Comprida_grossa", "Raia_fina", "Raia_grossa") or c.name.startswith("Raia_etapa"):
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)
cf = bpy.data.collections.get("Classica_fina") or bpy.data.collections["Papel_original"]; cf.name = "Papel_original"
for o in cf.objects: o.location.x = X_PAPEL
for b in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
    for x in list(b):
        if x.users == 0: b.remove(x)

# ------------------------------------------------------------------ rótulos
rot = bpy.data.collections.get("Rotulos") or bpy.data.collections.new("Rotulos")
if rot.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(rot)
for o in list(rot.objects): bpy.data.objects.remove(o, do_unlink=True)
mt = bpy.data.materials.get("Rotulo") or bpy.data.materials.new("Rotulo"); mt.use_nodes = True
b = mt.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (0.02, 0.02, 0.025, 1); b.inputs["Roughness"].default_value = 0.6
def rotulo(texto, x, z, tam):
    cu = bpy.data.curves.new("rot_" + texto, 'FONT'); cu.body = texto; cu.size = tam; cu.align_x = 'CENTER'; cu.extrude = 0.004
    o = bpy.data.objects.new("Rotulo_" + texto, cu); rot.objects.link(o); o.location = (x, 0.0, z); o.rotation_euler = (math.radians(90), 0, 0)
    cu.materials.append(mt)
rotulo("PAPEL (original)", X_PAPEL, 2.92, 0.12)
rotulo("PLÁSTICO LISO", sum(XP) / 4, 2.92, 0.15)
rotulo("TECIDO GUARDA-CHUVA", sum(XT) / 5, 2.92, 0.15)
for (nome, *_r), x in zip(PL, XP): rotulo(nome.split("_", 1)[1].replace("fume", "fumê"), x, 2.70, 0.055)
for (nome, *_r), x in zip(TE, XT): rotulo(nome.split("_", 1)[1].replace("_molhada", " molhada").replace("bicolor", "bicolor"), x, 2.70, 0.055)

# ------------------------------------------------------------------ luz de dia + luz por trás (translucidez) e céu
sc = bpy.context.scene
for e in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try: sc.render.engine = e; break
    except Exception: pass
try: sc.eevee.taa_samples = 32
except Exception: pass
if "Parede_foto" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Parede_foto"], do_unlink=True)
foto = bpy.data.collections["Foto"]
if "Luz_contra" not in bpy.data.objects:
    d = bpy.data.lights.new("Luz_contra", 'AREA'); o = bpy.data.objects.new("Luz_contra", d); foto.objects.link(o)
lc = bpy.data.objects["Luz_contra"]; lc.hide_viewport = lc.hide_render = False; lc.data.shape = 'RECTANGLE'; lc.data.size = 9.0; lc.data.size_y = 2.0; lc.data.energy = 900
lc.location = (-0.4, 1.6, 2.3); lc.rotation_euler = (math.radians(-90), 0, 0)
sol = bpy.data.objects["Sol"]; sol.rotation_euler = (math.radians(50), 0, math.radians(25)); sol.data.energy = 3.5
pre = bpy.data.objects["Preenche"]; pre.location = (-0.4, -3.0, 2.2); pre.data.size = 9; pre.data.energy = 250
# mundo: céu liso atrás (o que a câmera vê) + HDRI de pátio do próprio Blender (CC0, datafiles/studiolights) nos reflexos e na luz
w = bpy.data.worlds.new("Mundo_impermeavel"); sc.world = w; w.use_nodes = True; wn = w.node_tree.nodes; wl = w.node_tree.links
for n in list(wn): wn.remove(n)
env = wn.new("ShaderNodeTexEnvironment"); env.image = bpy.data.images.load("C:/Program Files/Blender Foundation/Blender 5.2/5.2/datafiles/studiolights/world/courtyard.exr", check_existing=True)
hs = wn.new("ShaderNodeHueSaturation"); hs.inputs["Saturation"].default_value = 0.25; wl.new(env.outputs["Color"], hs.inputs["Color"])
ti = wn.new("ShaderNodeMix"); ti.data_type = 'RGBA'; ti.blend_type = 'MULTIPLY'; ti.inputs[0].default_value = 0.6
wl.new(hs.outputs[0], ti.inputs[6]); ti.inputs[7].default_value = (0.70, 0.82, 1.0, 1)          # reflexo puxado para o céu (sem o bege do pátio)
b1 = wn.new("ShaderNodeBackground"); b1.inputs["Strength"].default_value = 0.6; wl.new(ti.outputs[2], b1.inputs["Color"])
b2 = wn.new("ShaderNodeBackground"); b2.inputs["Color"].default_value = (0.55, 0.68, 0.85, 1); b2.inputs["Strength"].default_value = 0.8
lp = wn.new("ShaderNodeLightPath"); mx = wn.new("ShaderNodeMixShader")
wl.new(lp.outputs["Is Camera Ray"], mx.inputs[0]); wl.new(b1.outputs[0], mx.inputs[1]); wl.new(b2.outputs[0], mx.inputs[2])
ow = wn.new("ShaderNodeOutputWorld"); wl.new(mx.outputs[0], ow.inputs["Surface"])
for k in ("taa_render_samples", "taa_samples"):
    try: setattr(sc.eevee, k, 64)
    except Exception: pass
cam = bpy.data.objects["Cam_foto"]; sc.camera = cam
sc.render.resolution_x, sc.render.resolution_y = 1920, 1000
cam.location = (-0.45, -10.4, 2.15); cam.rotation_euler = (math.radians(90), 0, 0); cam.data.lens = 40; cam.data.dof.use_dof = False
bpy.ops.wm.save_mainfile()
print("salvo", bpy.data.filepath)
