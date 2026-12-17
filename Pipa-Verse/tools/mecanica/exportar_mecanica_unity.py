# [19/10/2026] Exporta a fachada APROVADA da mecânica (G129) para o Unity — mesmo formato das lojas (tools/fachadas/exportar_lojas_unity.py):
# FBX com SM_Sign_ReeloMecanica (+ _LOD1/_LOD2 dizimadas), SM_Facade_ReeloMecanica e SM_Rampa_ReeloMecanica (rampas da sarjeta, com
# colisor de malha no Unity), em coordenadas do MUNDO (Blender X,Y,Z = Unity x,z,y), + ReeloMecanica.json (materiais e colisores).
# Trabalha em cópias e apaga no fim: a cena do Blender não muda.
import bpy, bmesh, json, os
from mathutils import Vector

SAI = r"D:\Pipa Verse\Pipa-Verse\tools\mecanica\unity"
os.makedirs(SAI, exist_ok=True)
LOJA = "ReeloMecanica"
RAMPA = ("Guia_Rebaixada",)
COLIDE = ("Pneus",)          # caixas de colisão por objeto solto na calçada

def visivel(o):
    return o.type == 'MESH' and o.visible_get() and not o.hide_render

def camada(o, sign, fac):
    c = o; anc = []
    while c.parent: c = c.parent; anc.append(c.name)
    if o == sign or sign.name in anc: return "Sign"
    if fac.name not in anc: return None
    g = o
    while g.parent != fac: g = g.parent
    return "Rampa" if g.name.startswith(RAMPA) else "Facade"

def juntar(nome, objs, col_tmp):
    bm = bmesh.new(); mats = []; dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        me = o.evaluated_get(dg).to_mesh(); me.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        idx = []
        for s in o.material_slots:
            if s.material not in mats: mats.append(s.material)
            idx.append(mats.index(s.material))
        n0 = len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        for f in bm.faces[n0:]: f.material_index = idx[f.material_index] if idx and f.material_index < len(idx) else 0
        o.evaluated_get(dg).to_mesh_clear()
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(nome, me); col_tmp.objects.link(ob); return ob

def info_material(m):
    b = m.node_tree.nodes.get("Principled BSDF")
    cor = list(m.get("cor_marca", list(b.inputs["Base Color"].default_value)))
    base = bpy.data.materials.get(m.get("material_base", m.name)) or m
    if m.get("tipo_textura") not in (None, "acm"): cor = list(base.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value)
    d = {"nome": m.name, "tipo": m.get("tipo_textura", "liso"), "cor": cor[:4],
         "rug": b.inputs["Roughness"].default_value if not b.inputs["Roughness"].is_linked else None,
         "metal": b.inputs["Metallic"].default_value, "alfa": b.inputs["Alpha"].default_value}
    try:
        es = b.inputs["Emission Strength"].default_value; ec = list(b.inputs["Emission Color"].default_value)
        if es > 0 and max(ec[:3]) > 0 and "Luz" in m.name: d["emissao"] = [ec[0], ec[1], ec[2], es]
    except Exception: pass
    if "Vidro" in m.name: d["tipo"] = "vidro_escuro"
    return d

def unity(v): return [round(v.x, 4), round(v.z, 4), round(v.y, 4)]
def caixa_mundo(objs):
    ps = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return (Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps))), Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps))))

sign, fac, pf = bpy.data.objects["SIGN_" + LOJA], bpy.data.objects["FACADE_" + LOJA], bpy.data.objects["PF_Shop_" + LOJA]
col_tmp = bpy.data.collections.new("_EXPORT_TMP"); bpy.context.scene.collection.children.link(col_tmp)
try:
    tudo = [o for o in [sign, fac] + list(sign.children_recursive) + list(fac.children_recursive) if visivel(o)]
    cam = {}
    for o in tudo:
        k = camada(o, sign, fac)
        if k: cam.setdefault(k, []).append(o)
    novos = [juntar(f"SM_{k}_{LOJA}", objs, col_tmp) for k, objs in cam.items()]
    s0 = next(o for o in novos if o.name.startswith("SM_Sign_"))
    for lod, ratio in (("LOD1", 0.45), ("LOD2", 0.15)):
        c = s0.copy(); c.data = s0.data.copy(); c.name = f"{s0.name}_{lod}"; col_tmp.objects.link(c)
        d = c.modifiers.new("Reduz", 'DECIMATE'); d.ratio = ratio; novos.append(c)
    f0 = next(o for o in novos if o.name.startswith("SM_Facade_"))
    c = f0.copy(); c.data = f0.data.copy(); c.name = f"{f0.name}_LOD1"; col_tmp.objects.link(c)
    d = c.modifiers.new("Reduz", 'DECIMATE'); d.ratio = 0.35; novos.append(c)
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in novos: o.select_set(True)
    bpy.context.view_layer.objects.active = novos[0]
    caminho = os.path.join(SAI, f"SM_Shop_{LOJA}.fbx")
    bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS',
                             path_mode='STRIP', embed_textures=False, add_leaf_bones=False)
    mats = {}
    for o in novos:
        for m in o.data.materials:
            if m and m.name not in mats: mats[m.name] = info_material(m)
    colis = []
    mn, mx = caixa_mundo([o for o in sign.children_recursive if visivel(o)]); colis.append({"nome": "Collider_Sign", "min": unity(mn), "max": unity(mx)})
    pn = bpy.data.objects["Pneus"]
    grupos = {"Collider_Pneus_Pilha": [o for o in pn.children if o.name.startswith("Pneu_Pilha")],
              "Collider_Pneu_Encostado": [o for o in pn.children if o.name.startswith("Pneu_Encostado")],
              "Collider_Galao": [o for o in pn.children if o.name.startswith("Galao_")]}
    for n, objs in grupos.items():
        mn, mx = caixa_mundo(objs); colis.append({"nome": n, "min": unity(mn), "max": unity(mx)})
    for i in range(2):
        mn, mx = caixa_mundo([o for o in bpy.data.objects[f"Portao_{i}"].children_recursive if visivel(o)])
        colis.append({"nome": f"Collider_Portao_{i}", "min": unity(mn), "max": unity(mx)})
    mn, mx = caixa_mundo([o for o in bpy.data.objects["Porta_Pedestre"].children_recursive if visivel(o) and not o.name.startswith("Porta_Soleira")])
    colis.append({"nome": "Collider_Porta", "min": unity(mn), "max": unity(mx)})
    dados = {"loja": LOJA, "pivo": unity(pf.matrix_world.translation), "fbx": os.path.basename(caminho), "malhas": [o.name for o in novos],
             "materiais": list(mats.values()), "colisores": colis}
    json.dump(dados, open(os.path.join(SAI, f"{LOJA}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("exportado:", {o.name: len(o.data.polygons) for o in novos}, "materiais", len(mats))
finally:
    for o in list(col_tmp.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col_tmp)
