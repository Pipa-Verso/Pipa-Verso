# Exporta para o Unity (17/10/2026) as lojas aprovadas (Reelo Bikes, Reelo Skate) ou a pista de skate aprovada, a partir do
# .blend ABERTO, sem alterar a cena (trabalha em cópias e apaga no fim). Mesmo método das lojas da Vila
# (tools/fachadas/exportar_lojas_unity.py), com duas diferenças:
#  1) coordenadas LOCAIS do prefab (pivô no pé da fachada / centro da pista; frente da loja = +Y do Blender = +Z do Unity),
#     para montar a mesma loja em vários prédios e direções;
#  2) materiais com IMAGENS (texturas reais dos assets e PBR CC0): o JSON leva cor, normal, rugosidade e metal de cada
#     material; imagens embutidas (glb) são gravadas em PNG ao lado do FBX.
# Uso pela fila: definir ALVOS = ["ReeloBikes", "ReeloSkate"] ou ["PISTA_SkateReelo"] antes de executar.
import bpy, bmesh, json, os, re
from mathutils import Matrix, Vector

SAI = r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas\unity_export"
TEXS = os.path.join(SAI, "Textures")
os.makedirs(TEXS, exist_ok=True)
ALVOS = globals().get("ALVOS", ["ReeloBikes", "ReeloSkate"])

def seguro(n): return re.sub(r"[^A-Za-z0-9_.-]", "_", n)

def imagem_de(sock, visto=None):
    """Primeira imagem a montante de um soquete (atravessa Mix, Math, Normal Map, Separate)."""
    visto = visto or set()
    if not sock.is_linked: return None
    n = sock.links[0].from_node
    if n in visto: return None
    visto.add(n)
    if n.type == 'TEX_IMAGE' and n.image: return n.image, sock.links[0].from_socket.name
    for i in n.inputs:
        r = imagem_de(i, visto)
        if r: return r
    return None

def arquivo_imagem(im):
    """Caminho de uma imagem no disco; embutidas/geradas são gravadas em PNG na pasta Textures."""
    p = bpy.path.abspath(im.filepath) if im.filepath else ""
    if p and os.path.exists(p) and not im.packed_file: return p
    dst = os.path.join(TEXS, seguro(im.name.rsplit(".", 1)[0]) + ".png")
    if not os.path.exists(dst):
        c = im.copy(); c.filepath_raw = dst; c.file_format = 'PNG'
        try: c.save()
        except Exception: c.save_render(dst)
        bpy.data.images.remove(c)
    return dst

def info_material(m):
    d = {"nome": m.name, "tipo": m.get("tipo_textura", m.get("tipo", "liso")) or "liso"}
    if not m.use_nodes or not m.node_tree.nodes.get("Principled BSDF") and not any(n.type == 'BSDF_PRINCIPLED' for n in m.node_tree.nodes):
        d["cor"] = list(m.diffuse_color); return d
    b = m.node_tree.nodes.get("Principled BSDF") or next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    cor = list(m.get("cor_marca", list(b.inputs["Base Color"].default_value)))
    d.update({"cor": cor[:4], "rug": b.inputs["Roughness"].default_value, "metal": b.inputs["Metallic"].default_value, "alfa": b.inputs["Alpha"].default_value})
    # imagens
    for chave, sock in (("img_cor", b.inputs["Base Color"]), ("img_rug", b.inputs["Roughness"]), ("img_metal", b.inputs["Metallic"]), ("img_normal", b.inputs["Normal"]), ("img_alfa", b.inputs["Alpha"])):
        r = imagem_de(sock)
        if r: d[chave] = arquivo_imagem(r[0]); d[chave + "_saida"] = r[1]
    # tinta multiplicada sobre a imagem de cor (ShaderNodeMix MULTIPLY): o Unity faz _BaseColor × _BaseMap
    if b.inputs["Base Color"].is_linked:
        n = b.inputs["Base Color"].links[0].from_node
        if n.type == 'MIX' and n.blend_type == 'MULTIPLY': d["cor"] = list(n.inputs[7].default_value)[:4]
        elif "img_cor" in d: d["cor"] = [1, 1, 1, 1]
    if "MAT_Skate_Estampa_" in m.name: d["tipo"] = "skate"; d["estampa"] = int(m.name.split("_")[-1].split(".")[0])
    try:
        es = b.inputs["Emission Strength"].default_value; ec = list(b.inputs["Emission Color"].default_value)
        if es > 0 and max(ec[:3]) > 0: d["emissao"] = [ec[0], ec[1], ec[2], es]
    except Exception: pass
    for k in ("Vidro", "Espelho", "Neon", "Luz"):
        if k in m.name: d["tipo"] = {"Vidro": "vidro", "Espelho": "espelho"}.get(k, d["tipo"])
    if m.name.startswith("MAT_Pix_"): d["tipo"] = "decalque"
    return d

def camada_loja(o, sign, fac):
    # folhas da porta de vidro (e puxadores) em objetos próprios: no Unity elas deslizam (PortaAutomatica)
    if "_Porta_Folha_0" in o.name or "_Porta_Puxador_0" in o.name: return "Porta0"
    if "_Porta_Folha_1" in o.name or "_Porta_Puxador_1" in o.name: return "Porta1"
    c = o; anc = []
    while c.parent: c = c.parent; anc.append(c.name)
    if sign.name in anc: return "Sign"
    g = o
    while g.parent and g.parent != fac: g = g.parent
    base = g.name if g.parent == fac else ""
    if base.startswith("Calcada_"): return "Calcada"
    if base.startswith("Loja_Interior"):
        n = o.name
        if n.startswith(("Loja_Piso", "Loja_Parede", "Loja_Teto", "Loja_Lambri", "Loja_Faixa", "Loja_Painel_Luz")): return "Interior_Estrutura"
        return "Interior_Detalhes"
    return "Facade"

def camada_pista(o):
    n = o.name
    if n.startswith("Pix_"): return "Pix"
    if n.startswith("Poste_"): return "Postes"
    if any(k in n for k in ("Coping", "Cantoneira", "Corrimao", "Rail", "Tubo", "Pe_", "Sapata", "Guarda", "Chapa")): return "Metal"
    return "Concreto"

def visivel(o): return o.type == 'MESH' and not o.name.startswith(("Collider", "Grind_")) and not o.hide_render

def juntar(nome, objs, base_inv, col_tmp):
    bm = bmesh.new(); mats = []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        ev = o.evaluated_get(dg); me = ev.to_mesh()
        M = base_inv @ o.matrix_world
        me.transform(M)
        if M.determinant() < 0: me.flip_normals()
        idx = []
        for s in o.material_slots:
            if s.material not in mats: mats.append(s.material)
            idx.append(mats.index(s.material))
        n0 = len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]: f.material_index = idx[f.material_index] if idx and f.material_index < len(idx) else 0
        ev.to_mesh_clear()
    # t01 12/11/2026: n-gonos côncavos (lateral dos quarter pipes: arco de 40 segmentos + chanfro) sumiam na importação do
    # FBX no Unity (lateral aberta). Triangula aqui, no Blender, tudo o que tem mais de 4 lados.
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], ngon_method='EAR_CLIP')
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(nome, me); col_tmp.objects.link(ob)
    return ob

def unity(v): return [round(v.x, 4), round(v.z, 4), round(v.y, 4)]

col_tmp = bpy.data.collections.new("_EXPORT_TMP"); bpy.context.scene.collection.children.link(col_tmp)
relat = {}
try:
    for alvo in ALVOS:
        pista = alvo.startswith("PISTA_")
        pf = bpy.data.objects[alvo if pista else "PF_Shop_" + alvo]
        base_inv = pf.matrix_world.inverted()
        cam = {}
        if pista:
            for o in pf.children_recursive:
                if visivel(o): cam.setdefault(camada_pista(o), []).append(o)
        else:
            sign, fac = bpy.data.objects["SIGN_" + alvo], bpy.data.objects["FACADE_" + alvo]
            for o in [sign, fac] + list(sign.children_recursive) + list(fac.children_recursive):
                if visivel(o): cam.setdefault(camada_loja(o, sign, fac), []).append(o)
        # móveis do pacote muito densos (rádio 120k, relógio 111k, painel 73k): dizimados só na exportação, com teto por peça
        # que ainda guarda a forma (≤ 8 mil faces por objeto pequeno, ≤ 20 mil no painel perfurado)
        temp_mods = []
        for objs in cam.values():
            for o in objs:
                nf = len(o.data.polygons)
                teto = 20000 if "Painel" in o.name else 8000
                if nf > teto:
                    md = o.modifiers.new("_ExpReduz", 'DECIMATE'); md.ratio = teto / nf; temp_mods.append((o, md))
        novos = [juntar(f"SM_{k}_{alvo}", objs, base_inv, col_tmp) for k, objs in cam.items()]
        for o, md in temp_mods: o.modifiers.remove(md)
        # LODs: placa (lojas) ou concreto (pista) dizimados
        chave = "SM_Sign_" if not pista else "SM_Concreto_"
        s0 = next((o for o in novos if o.name.startswith(chave)), None)
        if s0:
            for lod, ratio in (("LOD1", 0.45), ("LOD2", 0.15)):
                c = s0.copy(); c.data = s0.data.copy(); c.name = f"{s0.name}_{lod}"; col_tmp.objects.link(c)
                d = c.modifiers.new("Reduz", 'DECIMATE'); d.ratio = ratio; novos.append(c)
        for o in bpy.context.view_layer.objects: o.select_set(False)
        for o in novos: o.select_set(True)
        bpy.context.view_layer.objects.active = novos[0]
        caminho = os.path.join(SAI, f"SM_{'Pista' if pista else 'Shop'}_{alvo}.fbx")
        bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True,
                                 mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 apply_scale_options='FBX_SCALE_UNITS', path_mode='STRIP', embed_textures=False, add_leaf_bones=False)
        mats = {}
        for o in novos:
            for m in o.data.materials:
                if m and m.name not in mats: mats[m.name] = info_material(m)
        luzes, colis, grinds = [], [], []
        raizes = [pf] + list(pf.children_recursive)
        for o in raizes:
            if o.type == 'LIGHT':
                luzes.append({"nome": o.name, "pos": unity(base_inv @ o.matrix_world.translation), "cor": list(o.data.color), "energia_w": o.data.energy})
            if o.name.startswith("Grind_"):
                a = base_inv @ Vector(o["grind_a"]); b = base_inv @ Vector(o["grind_b"])
                grinds.append({"nome": o.name, "tipo": o["grind_tipo"], "a": unity(a), "b": unity(b)})
            if o.name.startswith("Collider") and o.type == 'MESH':
                bb = [base_inv @ o.matrix_world @ Vector(c) for c in o.bound_box]
                mn = Vector((min(p.x for p in bb), min(p.y for p in bb), min(p.z for p in bb))); mx = Vector((max(p.x for p in bb), max(p.y for p in bb), max(p.z for p in bb)))
                colis.append({"nome": o.name.split(".")[0] + "_" + o.parent.name.split("_")[0] if o.parent else o.name, "min": unity(mn), "max": unity(mx)})
        if not pista:
            fac = bpy.data.objects["FACADE_" + alvo]
            # 21/10/2026 (T23, Eduardo: "não consigo chegar perto da porta da loja de bike"): o grupo Calcada_* virava UMA caixa só
            # (paraciclo de um lado + calibrador do outro = parede invisível na frente da porta). Agora cada peça da calçada tem a sua.
            for g in [k for c in fac.children if c.name.startswith("Calcada_") for k in c.children] + [c for c in fac.children_recursive if c.name.startswith(("Loja_Balcao_Caixa", "Bancada_Tampo", "Funbox_Corpo", "Balcao_Vidro_Base", "Prateleira_", "Rack_Rodas_Base"))]:
                ms = [o for o in ([g] + list(g.children_recursive)) if visivel(o)]
                if not ms: continue
                ps = [base_inv @ o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
                mn = Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps))); mx = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps)))
                colis.append({"nome": "Collider_" + g.name.split(".")[0], "min": unity(mn), "max": unity(mx)})
        dados = {"alvo": alvo, "pista": pista, "fbx": os.path.basename(caminho), "malhas": [o.name for o in novos],
                 "materiais": list(mats.values()), "luzes": luzes, "colisores": colis, "grinds": grinds}
        json.dump(dados, open(os.path.join(SAI, f"{alvo}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        relat[alvo] = {o.name: len(o.data.polygons) for o in novos}
        for o in novos: bpy.data.objects.remove(o, do_unlink=True)
finally:
    for o in list(col_tmp.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col_tmp)
print("exportado:", json.dumps(relat, ensure_ascii=False))
