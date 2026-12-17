# Exporta as 3 lojas aprovadas (07/10) para o Unity, sem alterar a cena do Blender (trabalha em cópias e apaga no fim).
# Por loja: um FBX com as malhas juntadas por camada de LOD (SM_Sign_*, SM_Sign_*_LOD1/LOD2 dizimadas, SM_Facade_*,
# SM_Interior_*_Estrutura, SM_Interior_*_Detalhes, SM_Calcada_*) em coordenadas do MUNDO (Blender X,Y,Z = Unity x,z,y),
# + <loja>.json com materiais (tipo, cor, rugosidade, metal, emissão, alfa), luzes e caixas de colisão.
import bpy, bmesh, json, os, math
from mathutils import Matrix, Vector

SAI = r"D:\Pipa Verse\Pipa-Verse\tools\fachadas\unity"
os.makedirs(SAI, exist_ok=True)
LOJAS = {
    "ReeloPipas": ("SIGN_ReeloPipas", "FACADE_ReeloPipas", "PF_Shop_ReeloPipas"),
    "ReeloWear": ("SIGN_ReeloWear", "FACADE_ReeloWear", "PF_Shop_ReeloWear"),
    "BarbeariaDaQuebrada": ("SIGN_BarbeariaDaQuebrada", "FACADE_BarbeariaDaQuebrada", "PF_Shop_BarbeariaDaQuebrada"),
}
CALCADA = ("Expositor_Pipas", "Arara_Roupas", "Expositor_Bones", "Cavalete_Servicos")
INTERIOR = ("Loja_Interior", "Salao_Interior")
ESTRUTURA = ("Piso", "Parede", "Teto", "Rodape", "Faixa", "Friso", "Lambri", "Painel_Luz", "Balcao", "Caixa_Tampo", "Ilha_Base", "Ilha_Tampo",
             "Mesa_", "Bancada_", "Sofa_", "Estante_", "Painel_Pipas", "Expositor_Movel", "Expositor_Tampo", "Provador", "Trilho", "Neon_Placa")

def grupo_raiz(o, raiz):
    """Primeiro filho de 'raiz' na linha de pais de o."""
    c = o
    while c.parent and c.parent != raiz: c = c.parent
    return c.name if c.parent == raiz else None

def camada(o, sign, fac):
    anc = []; c = o
    while c.parent: c = c.parent; anc.append(c.name)
    if sign.name in anc or o == sign: return "Sign"
    g = grupo_raiz(o, fac)
    if g is None: return None
    base = g.split(".")[0]
    if base.startswith(CALCADA): return "Calcada"
    if base.startswith(INTERIOR):
        n = o.name
        if n.startswith(("Loja_", "Salao_")) and any(n.split("_", 1)[1].startswith(k) for k in ESTRUTURA): return "Interior_Estrutura"
        return "Interior_Detalhes"
    return "Facade"

def visivel(o):
    return o.type == 'MESH' and not o.name.startswith("Collider") and o.visible_get() and not o.hide_render

def juntar(nome, objs, col_tmp):
    """Cópias das malhas com a matriz do mundo aplicada, unidas num objeto só (materiais preservados por slot)."""
    bm = bmesh.new(); mats = []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        me = o.evaluated_get(dg).to_mesh()
        me.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        idx = []
        for s in o.material_slots:
            m = s.material
            if m not in mats: mats.append(m)
            idx.append(mats.index(m))
        n0 = len(bm.faces)
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]:
            f.material_index = idx[f.material_index] if idx and f.material_index < len(idx) else 0
        o.evaluated_get(dg).to_mesh_clear()
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(nome, me); col_tmp.objects.link(ob)
    return ob

def info_material(m):
    b = m.node_tree.nodes.get("Principled BSDF")
    cor = list(m.get("cor_marca", list(b.inputs["Base Color"].default_value)))
    d = {"nome": m.name, "tipo": m.get("tipo_textura", "liso"), "cor": cor[:4],
         "rug": b.inputs["Roughness"].default_value if not b.inputs["Roughness"].is_linked else None,
         "metal": b.inputs["Metallic"].default_value, "alfa": b.inputs["Alpha"].default_value}
    try:
        es = b.inputs["Emission Strength"].default_value; ec = list(b.inputs["Emission Color"].default_value)
        if es > 0 and max(ec[:3]) > 0 and ("Luz" in m.name or "Neon" in m.name): d["emissao"] = [ec[0], ec[1], ec[2], es]
    except Exception: pass
    if "Espelho" in m.name: d["tipo"] = "espelho"
    if "Cromo" in m.name: d["tipo"] = "cromo"
    if "Vidro" in m.name: d["tipo"] = "vidro"
    return d

def unity(v):  # Blender (X,Y,Z) -> Unity (x,y,z)
    return [round(v.x, 4), round(v.z, 4), round(v.y, 4)]

col_tmp = bpy.data.collections.new("_EXPORT_TMP"); bpy.context.scene.collection.children.link(col_tmp)
relat = {}
try:
    for loja, (sn, fn, pn) in LOJAS.items():
        sign, fac, pf = bpy.data.objects[sn], bpy.data.objects[fn], bpy.data.objects[pn]
        tudo = [o for o in [sign, fac] + list(sign.children_recursive) + list(fac.children_recursive) if visivel(o)]
        cam = {}
        for o in tudo:
            k = camada(o, sign, fac)
            if k: cam.setdefault(k, []).append(o)
        novos = []
        for k, objs in cam.items():
            novos.append(juntar(f"SM_{k.replace('Interior_', 'Interior_' )}_{loja}" if k != "Sign" else f"SM_Sign_{loja}", objs, col_tmp))
        # LODs da placa: cópias dizimadas
        s0 = next(o for o in novos if o.name.startswith("SM_Sign_"))
        for lod, ratio in (("LOD1", 0.45), ("LOD2", 0.15)):
            c = s0.copy(); c.data = s0.data.copy(); c.name = f"{s0.name}_{lod}"; col_tmp.objects.link(c)
            d = c.modifiers.new("Reduz", 'DECIMATE'); d.ratio = ratio
            novos.append(c)
        # exporta (seleção só dos novos)
        for o in bpy.context.view_layer.objects: o.select_set(False)
        for o in novos: o.select_set(True)
        bpy.context.view_layer.objects.active = novos[0]
        caminho = os.path.join(SAI, f"SM_Shop_{loja}.fbx")
        bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True,
                                 mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 apply_scale_options='FBX_SCALE_UNITS', path_mode='STRIP', embed_textures=False, add_leaf_bones=False)
        # materiais, luzes, colisores
        mats = {}
        for o in novos:
            for m in o.data.materials:
                if m and m.name not in mats: mats[m.name] = info_material(m)
        luzes = []
        for o in [sign, fac] + list(sign.children_recursive) + list(fac.children_recursive):
            if o.type == 'LIGHT':
                luzes.append({"nome": o.name, "pos": unity(o.matrix_world.translation), "cor": list(o.data.color), "energia_w": o.data.energy,
                              "tam": [getattr(o.data, "size", 0.5), getattr(o.data, "size_y", 0.5)]})
        colis = []
        cl = next((o for o in sign.children_recursive if o.name.startswith("Collider")), None)
        if cl:
            bb = [cl.matrix_world @ Vector(c) for c in cl.bound_box]
            mn = Vector((min(p.x for p in bb), min(p.y for p in bb), min(p.z for p in bb))); mx = Vector((max(p.x for p in bb), max(p.y for p in bb), max(p.z for p in bb)))
            colis.append({"nome": "Collider_Sign", "min": unity(mn), "max": unity(mx)})
        for g in [c for c in fac.children if c.name.split(".")[0].startswith(CALCADA)]:
            ms = [o for o in g.children_recursive if visivel(o)]
            if not ms: continue
            ps = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
            mn = Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps))); mx = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps)))
            colis.append({"nome": "Collider_" + g.name.split(".")[0], "min": unity(mn), "max": unity(mx)})
        dados = {"loja": loja, "pivo": unity(pf.matrix_world.translation), "fbx": os.path.basename(caminho),
                 "malhas": [o.name for o in novos], "materiais": list(mats.values()), "luzes": luzes, "colisores": colis}
        json.dump(dados, open(os.path.join(SAI, f"{loja}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        relat[loja] = {o.name: len(o.data.polygons) for o in novos}
        for o in novos: bpy.data.objects.remove(o, do_unlink=True)
finally:
    for o in list(col_tmp.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col_tmp)
print("exportado:", json.dumps(relat, ensure_ascii=False))
