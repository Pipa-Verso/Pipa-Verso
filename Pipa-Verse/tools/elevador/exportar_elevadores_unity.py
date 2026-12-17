# Exporta as 12 torres com entrada + recepção + elevador (APROVADAS 09/10) para o Unity, sem alterar a cena (cópias apagadas no fim).
# Por torre Tn: tools/elevador/unity/Torre_Tn.fbx (coordenadas do MUNDO do Blender; X,Y,Z → Unity x,z,y) com:
#   <Peca>_elev       … cópias alteradas das peças da torre (no Unity substituem as originais do mesmo tipo)
#   Tn_Recepcao       … tudo o que é fixo e novo (recepção, vitrine, letreiro, casa de máquinas/portal, poço, botoeiras, remendos)
#   Tn_Moveis         … sofá + balcão do Eduardo
#   Tn_Porta_Vidro_0/1… folhas da porta de vidro da entrada (abrem sozinhas no jogo)
#   Tn_Elev_<Parada>_Cabine / _Porta_left / _Porta_right … elevador do Eduardo (portas FECHADAS: quadro 1)
# + Torre_Tn.json: raiz da torre (para encaixar no Unity mesmo onde a torre foi deslocada), peças substituídas, materiais,
#   âncoras do jogo, portas do elevador (direção e curso), dobradiças das portas de vidro, luzes da recepção.
import bpy, bmesh, json, os, re
from mathutils import Vector

SAI = r"D:\Pipa Verse\Pipa-Verse\tools\elevador\unity"
TEX = os.path.join(SAI, "tex"); os.makedirs(TEX, exist_ok=True)
TORRES = globals().get("TORRES") or [f"T{i}" for i in range(1, 13)]
RAIZ = {"T3": "Torre_T3_NE_torre_vidro_escura"}

def unity(v): return [round(v.x, 4), round(v.z, 4), round(v.y, 4)]
def unity_dir(v): return [round(v.x, 5), round(v.z, 5), round(v.y, 5)]
def base(n): return re.sub(r"\.\d+$", "", n)

def juntar(nome, objs, col_tmp):
    bm = bmesh.new(); mats = []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        oe = o.evaluated_get(dg); me = oe.to_mesh()
        if me is None: continue
        me.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        idx = []
        for i, s in enumerate(o.material_slots if o.material_slots else [None]):
            m = s.material if s else None
            if m not in mats: mats.append(m)
            idx.append(mats.index(m))
        n0 = len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]:
            f.material_index = idx[f.material_index] if f.material_index < len(idx) else 0
        oe.to_mesh_clear()
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(nome, me); col_tmp.objects.link(ob)
    return ob

def salvar_img(img):
    if img is None: return None
    nome = re.sub(r"[^A-Za-z0-9_.-]", "_", base(img.name))
    if not nome.lower().endswith(".png"): nome += ".png"
    caminho = os.path.join(TEX, nome)
    if not os.path.exists(caminho):
        try:
            img2 = img.copy(); img2.filepath_raw = caminho; img2.file_format = 'PNG'; img2.save(); bpy.data.images.remove(img2)
        except Exception:
            try: img.save_render(caminho)
            except Exception as e: print("textura não salva:", img.name, e); return None
    return nome

def info_material(m):
    d = {"nome": m.name, "base": base(m.name)}
    if not m.use_nodes: return d
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b is None: return d
    def entrada_img(sock):
        if not sock.is_linked: return None
        n = sock.links[0].from_node
        while n.type not in ('TEX_IMAGE',) and n.inputs and any(i.is_linked for i in n.inputs):
            n = next(i for i in n.inputs if i.is_linked).links[0].from_node
        return n.image if n.type == 'TEX_IMAGE' else None
    cor = list(b.inputs["Base Color"].default_value)
    d.update({"cor": cor[:4], "rug": b.inputs["Roughness"].default_value, "metal": b.inputs["Metallic"].default_value,
              "alfa": b.inputs["Alpha"].default_value, "tex_cor": salvar_img(entrada_img(b.inputs["Base Color"]))})
    try:
        es = b.inputs["Emission Strength"].default_value; ec = list(b.inputs["Emission Color"].default_value)
        if es > 0 and max(ec[:3]) > 0 and not b.inputs["Emission Color"].is_linked: d["emissao"] = [ec[0], ec[1], ec[2], es]
    except Exception: pass
    if "Vidro" in m.name or "Glass" in m.name: d["tipo"] = "vidro"
    if "Espelho" in m.name: d["tipo"] = "espelho"
    if m.name.startswith("Elevator_t3_Material"): d["tipo"] = "elevador"
    return d

col_tmp = bpy.data.collections.new("_EXPORT_TMP"); bpy.context.scene.collection.children.link(col_tmp)
bpy.context.scene.frame_set(1)
relat = {}
try:
    for T in TORRES:
        col = bpy.data.collections[f"Elevador_{T}"]; colt = bpy.data.collections[f"Torre_{T}"]
        raiz = bpy.data.objects.get(RAIZ.get(T, "")) or next(o for o in colt.all_objects if o.name.startswith(f"Torre_{T}_"))
        visiveis = [o for o in col.all_objects if o.type in ('MESH', 'FONT', 'CURVE') and not o.hide_render]
        def sob(o, nome):
            c = o
            while c:
                if c.name == nome: return True
                c = c.parent
            return False
        grupos = {}
        for o in visiveis:
            n = o.name
            m_el = re.match(rf"^{T}_Elevador_(Terreo|Topo)_(.+)$", n)
            if m_el:
                parada, peca = m_el.groups()
                k = f"{T}_Elev_{parada}_Porta_{peca.split('_')[1]}" if peca.startswith("Door_") else f"{T}_Elev_{parada}_Cabine"
            elif re.search(r"_Vitrine_Porta_(Folha|Puxador)_0", n): k = f"{T}_Porta_Vidro_0"
            elif re.search(r"_Vitrine_Porta_(Folha|Puxador)_1", n): k = f"{T}_Porta_Vidro_1"
            elif sob(o, f"{T}_Sofa") or sob(o, f"{T}_Balcao"): k = f"{T}_Moveis"
            else: k = f"{T}_Recepcao"
            grupos.setdefault(k, []).append(o)
        novos = [juntar(k, objs, col_tmp) for k, objs in grupos.items()]
        subst = []
        for o in [x for x in colt.all_objects if x.name.endswith("_elev") and x.type == 'MESH']:
            orig = base(o.name[:-5]); c = juntar(f"{orig}_elev", [o], col_tmp); novos.append(c); subst.append(orig)
        for o in bpy.context.view_layer.objects: o.select_set(False)
        for o in novos: o.select_set(True)
        bpy.context.view_layer.objects.active = novos[0]
        caminho = os.path.join(SAI, f"Torre_{T}.fbx")
        bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                                 axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS',
                                 path_mode='STRIP', embed_textures=False, add_leaf_bones=False)
        mats = {}
        for o in novos:
            for m in o.data.materials:
                if m and m.name not in mats: mats[m.name] = info_material(m)
        # âncoras (vazios "Tn_<nome>"), portas do elevador, dobradiças das portas de vidro
        anc = {}
        for o in col.all_objects:
            if o.type == 'EMPTY' and o.empty_display_type == 'ARROWS' and o.name.startswith(T + "_"):
                M = o.matrix_world; anc[o.name[len(T) + 1:]] = {"pos": unity(M.translation), "frente": unity_dir((M.to_3x3() @ Vector((0, 1, 0))).normalized())}
        portas = {}
        for parada in ("Terreo", "Topo"):
            g = bpy.data.objects.get(f"{T}_Elevador_{parada}")
            if not g: continue
            Mg = g.matrix_world
            d = {"centro": unity(Mg.translation), "frente": unity_dir((Mg.to_3x3() @ Vector((0, 1, 0))).normalized()), "folhas": {}}
            for lado in ("left", "right"):
                o = bpy.data.objects.get(f"{T}_Elevador_{parada}_Door_{lado}")
                if o: d["folhas"][lado] = {"abre": unity_dir((Mg.to_3x3() @ Vector((o.get("abre_para", 1.0), 0, 0))).normalized()), "curso": o.get("curso", 0.68)}
            portas[parada] = d
        vidro = {}
        r = bpy.data.objects[f"Elevador_{T}"]; Mr = r.matrix_world
        for k in (0, 1):
            pecas = grupos.get(f"{T}_Porta_Vidro_{k}", [])
            if not pecas: continue
            vs = [Mr.inverted() @ (o.matrix_world @ Vector(c)) for o in pecas for c in o.bound_box]
            u0 = min(v.x for v in vs); u1 = max(v.x for v in vs); w = (min(v.y for v in vs) + max(v.y for v in vs)) / 2
            dob_u, livre_u = (u0, u1) if k == 0 else (u1, u0)
            vidro[str(k)] = {"dobradica": unity(Mr @ Vector((dob_u, w, 0))), "fechada": unity_dir(Mr.to_3x3() @ Vector((1 if k == 0 else -1, 0, 0))),
                             "aberta": unity_dir(Mr.to_3x3() @ Vector((0, 1, 0)))}
        luzes = [{"nome": o.name, "pos": unity(o.matrix_world.translation), "energia_w": o.data.energy, "tam": [o.data.size, getattr(o.data, "size_y", o.data.size)]}
                 for o in col.all_objects if o.type == 'LIGHT']
        dados = {"torre": T, "raiz_nome": raiz.name, "raiz_blender": unity(raiz.matrix_world.translation), "fbx": os.path.basename(caminho),
                 "malhas": [o.name for o in novos], "substitui": sorted(set(subst)), "materiais": list(mats.values()),
                 "ancoras": anc, "elevador": portas, "porta_vidro": vidro, "luzes": luzes}
        json.dump(dados, open(os.path.join(SAI, f"Torre_{T}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        relat[T] = {o.name: len(o.data.polygons) for o in novos}
        for o in novos: bpy.data.objects.remove(o, do_unlink=True)
finally:
    for o in list(col_tmp.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col_tmp)
for T, d in relat.items(): print(T, sum(d.values()), "faces |", ", ".join(f"{k}:{v}" for k, v in d.items()))
