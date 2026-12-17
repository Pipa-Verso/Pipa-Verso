# 18/11/2026 (T8): CÓPIA de tools/historia/cap2/pipa/modelos_ref/exportar_unity.py que exporta SÓ o _LOD1 (mais leve) das pipas em SO,
# em cenarios/pipa_realista/modelos_ref/export_t8. Não salva o .blend.
# Original: 28/10/2026: exporta as 49 pipas APROVADAS (Pipas_Modelos_Referencia.blend) para o Unity. Roda no Blender visível pela fila.
# Não altera nem salva o .blend aprovado: cada peça é copiada (malha avaliada, com espessura) para objetos temporários.
# Por pipa, 3 glb em cenarios/pipa_realista/modelos_ref/export: <nome>_LOD0 (o aprovado), _LOD1 (~30 %) e _LOD2 (céu, ~6 %, sem linhas).
# Cada glb tem até 5 objetos: Vela (vela + aba), Varetas (bambu/fibra/manga/conector), Linha (armação, cabresto, amarração, tensores),
# Enfeite (laços e bolinhas das pontas) e Cauda (rabos, fitas, biruta, rabiola: some na pipa em voo, que usa a rabiola com física).
# Materiais só com o nome (o Unity monta os materiais: importar_pipas_modelos.cs). Lista dos materiais em export/materiais.json.
# Eixos: frente = −Y, cima = +Z, origem no meio da ponta de baixo da vela (como a pipa aprovada).
import bpy, os, json, sys
sys.path.insert(0, 'D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref')
import importlib, cauda_ossos; importlib.reload(cauda_ossos)
from mathutils import Matrix

OUT = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/modelos_ref/export_t8"
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref"
os.makedirs(OUT + "/tex", exist_ok=True)
ORDEM = [l for l in open(AQUI + "/ordem.txt", encoding="utf-8").read().split("\n") if l.strip()]
SO = globals().get("SO")

def parte(nome_obj, pipa):
    n = nome_obj[len(pipa) + 1:]
    if n.startswith(("vela", "aba")): return "Vela"
    if n.startswith(("vareta", "manga", "conector")): return "Varetas"
    if n.startswith(("laco_ponta", "bolinha")): return "Enfeite"
    if n.startswith(("rabo", "fita", "laco", "biruta", "rabiola")): return "Cauda"
    return "Linha"   # linha_armacao, tensor, cabresto, amarracao

RAZAO = {1: globals().get("RAZAO1") or {"Vela": 0.12, "Varetas": 0.2, "Linha": 0.2, "Enfeite": 0.3, "Cauda": 0.2},   # 18/11 T8: LOD1 leve das quadradas
         2: {"Vela": 0.06, "Varetas": 0.15, "Enfeite": 0.15, "Cauda": 0.08}}

def mat_info(m):
    """Como o Unity monta este material."""
    n = m.name; b = m.node_tree.nodes.get("Principled BSDF") if m.use_nodes else None
    cor = list(b.inputs["Base Color"].default_value)[:3] if b else [1, 1, 1]
    if n.endswith(("_seda", "_nylon", "_plastico")):
        p, tipo = n.rsplit("_", 1); return dict(tipo="vela", material=tipo, pipa=p)
    if n == "Ref_vareta_bambu": return dict(tipo="bambu")
    if n == "Ref_vareta_fibra": return dict(tipo="fibra")
    if n == "Ref_manga_dacron": return dict(tipo="manga")
    if n == "Ref_linha": return dict(tipo="linha")
    if n.startswith("Ref_sacola_"): return dict(tipo="sacola", cor=cor, preta=n == "Ref_sacola_preto")
    if n.startswith("Ref_faixas_"):
        im = next(nd.image for nd in m.node_tree.nodes if nd.type == 'TEX_IMAGE' and nd.image)
        arq = f"{OUT}/tex/{n}.png"; im.save(filepath=arq)
        return dict(tipo="faixas", tex=os.path.basename(arq), n=im.size[0])
    if n.startswith("Ref_fita_"): return dict(tipo="fita", cor=cor)
    return dict(tipo="outro", cor=cor)

MATS = {}
def juntar(nome, objs, vazio, dg):
    """Cópia avaliada (com espessura) das peças, no espaço da pipa, numa malha só (triangulada)."""
    inv = vazio.matrix_world.inverted(); novos = []
    for o in objs:
        oe = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(oe, preserve_all_data_layers=True, depsgraph=dg)
        me.transform(inv @ o.matrix_world)
        t = bpy.data.objects.new(nome + "_tmp", me); bpy.context.scene.collection.objects.link(t); novos.append(t)
    bpy.ops.object.select_all(action='DESELECT')
    for t in novos: t.select_set(True)
    bpy.context.view_layer.objects.active = novos[0]
    if len(novos) > 1:
        with bpy.context.temp_override(active_object=novos[0], selected_editable_objects=novos, selected_objects=novos):
            bpy.ops.object.join()
    o = novos[0]; o.name = nome; o.data.name = nome
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(o.data); bm.free()
    for m in o.data.materials:
        if m and m.name not in MATS: MATS[m.name] = mat_info(m)
    return o

def exportar(arq, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=arq, export_format='GLB', use_selection=True, export_apply=True, export_yup=True,
                              export_texcoords=True, export_normals=True, export_tangents=True, export_materials='EXPORT', export_image_format='NONE',
                              export_skins=True, export_animations=False)

def apagar(objs):
    for o in objs:
        me = o.data; bpy.data.objects.remove(o, do_unlink=True)
        if me is not None and me.users == 0:
            (bpy.data.armatures if isinstance(me, bpy.types.Armature) else bpy.data.meshes).remove(me)

relatorio = {}
dg = bpy.context.evaluated_depsgraph_get()
for nome in ORDEM:
    if SO and nome not in SO: continue
    col = bpy.data.collections[nome]; vazio = bpy.data.objects["Pipa_" + nome]
    grupos = {}
    for o in col.objects:
        if o.type == 'MESH': grupos.setdefault(parte(o.name, nome), []).append(o)
    rel = {}
    for lod in (1,):   # 18/11 T8: só o LOD1 (o LOD0 aprovado e o LOD2 não mudam)
        objs = []
        for p, lst in grupos.items():
            if lod == 2 and p == "Linha": continue
            arm = None
            if p == "Cauda":
                # 28/10 (Eduardo): a cauda do modelo fica, com física: cadeias de ossos + pesos (cauda_ossos.py)
                arm, o, cadeias = cauda_ossos.montar(nome, lst, vazio, dg)
                for m in o.data.materials:
                    if m and m.name not in MATS: MATS[m.name] = mat_info(m)
                if lod == 0: rel["cadeias"] = cadeias
            else:
                o = juntar(p, lst, vazio, dg)
            if lod:
                d = o.modifiers.new("lod", 'DECIMATE'); d.decimate_type = 'COLLAPSE'; d.ratio = RAZAO[lod][p]; d.use_collapse_triangulate = True
                with bpy.context.temp_override(object=o, active_object=o):
                    bpy.ops.object.modifier_apply(modifier="lod")
            for pg in o.data.polygons: pg.use_smooth = True
            if arm is not None: cauda_ossos.ligar(arm, o); objs.append(arm)
            objs.append(o)
        exportar(f"{OUT}/{nome}_LOD{lod}.glb", objs)
        rel[f"LOD{lod}"] = sum(len(o.data.polygons) for o in objs if o.type == 'MESH')
        apagar(objs)
    relatorio[nome] = dict(tris=rel, partes=sorted(grupos))
    print(nome, rel, sorted(grupos))
json.dump(MATS, open(f"{OUT}/materiais_t8.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
json.dump(relatorio, open(f"{OUT}/relatorio_t8.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("materiais:", len(MATS), "| glb:", len([f for f in os.listdir(OUT) if f.endswith(".glb")]))
print("o .blend aprovado NÃO foi salvo (sujo =", bpy.data.is_dirty, ")")
