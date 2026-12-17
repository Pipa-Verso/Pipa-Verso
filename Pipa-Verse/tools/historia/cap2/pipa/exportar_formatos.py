# 17/10/2026 missão 2.2: exporta os formatos APROVADOS (Pipa_Formatos_APROVADO_2026-10-17.blend) para o Unity.
# Mesmo gerador e mesma divisão de objetos do exportar_pipa.py (Papel, Armacao, Rabiola; materiais Pipa_seda_cima/baixo,
# Pipa_vareta, Pipa_linha, Pipa_rabiola_0..2), mas SEM texturas dentro do glb (só o nome do material): o Unity usa os
# materiais de Resources/PipaRealista/mat pelo nome (PipaRealista.cs). Sai em cenarios/pipa_realista/export:
#  - Pipa_<formato>_<vareta>_LOD0/1/2.glb (a clássica fina continua sendo Pipa_LOD0/1/2.glb)
#  - Pipa_<formato>_<vareta>_Montagem.glb: a pipa por etapa na bancada (Soltas, Cruz, Armacao, Papel, Cabresto, Rabiola)
# Uso: bash bl.sh exportar_formatos.py 3000   (SO = "classica_fina" refaz só a clássica fina sem texturas)
import bpy, os, bmesh

PASTA = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa"
OUT = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/export"
os.makedirs(OUT, exist_ok=True)
CODIGO = open(PASTA + "/gerar_pipa.py", encoding="utf-8").read()

def limpar():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    for b in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for x in list(b):
            if x.users == 0: b.remove(x)

def carregar(lod, formato, vareta, etapa="completa"):
    g = {"__name__": "__fila__", "bpy": bpy, "MODO": "exportar", "LOD": lod, "SEM_LIMPAR": True,
         "FORMATO": formato, "VARETA": vareta, "ETAPA": etapa}
    try: exec(compile(CODIGO, PASTA + "/gerar_pipa.py", "exec"), g)
    except SystemExit: pass
    mats = {}
    def m(nome):
        if nome not in mats: mats[nome] = bpy.data.materials.new(nome)
        return mats[nome]
    g["papel"] = lambda _p: (m("Pipa_seda_cima"), m("Pipa_seda_baixo"))
    g["plastico"] = lambda k: m(f"Pipa_rabiola_{k}")
    g["M_VARETA"] = m("Pipa_vareta"); g["M_LINHA"] = m("Pipa_linha")
    return g

def juntar(nome, objs):
    objs = [o for o in objs if o is not None]
    if not objs: return None
    for o in objs:
        bpy.context.view_layer.objects.active = o
        for md in list(o.modifiers):
            with bpy.context.temp_override(object=o, active_object=o):
                bpy.ops.object.modifier_apply(modifier=md.name)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, selected_objects=objs):
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = nome; o.data.name = nome
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(o.data); bm.free()
    for p in o.data.polygons: p.use_smooth = True
    return o

def exportar(arquivo, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{arquivo}", export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_texcoords=True, export_normals=True, export_tangents=True,
                              export_materials='PLACEHOLDER')
    print(arquivo, round(os.path.getsize(f"{OUT}/{arquivo}") / 1e6, 2), "MB")

def tris(objs): return sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)

def pipa_lod(formato, vareta, lod):
    limpar(); g = carregar(lod, formato, vareta)
    col = g["pipa"]("P", None, None, [0, 1, 2], (0, 0, 0), semente=1)
    papel = juntar("Papel", [o for o in col.objects if "_papel" in o.name or "_aba_" in o.name])
    rab = juntar("Rabiola", [o for o in col.objects if "rabiola" in o.name])
    arm = juntar("Armacao", [o for o in col.objects if o.type == 'MESH' and o.name not in ("Papel", "Rabiola")])
    return [papel, arm, rab]

def montagem(formato, vareta):
    partes = []
    limpar()
    for etapa, nome in (("varetas", "Soltas"), ("cruz", "Cruz"), ("armacao", "Armacao")):
        g = carregar(0, formato, vareta, etapa)
        col = g["pipa"](nome + "_", None, None, [0, 1, 2], (0, 0, 0), semente=1)
        partes.append(juntar(nome, [o for o in col.objects if o.type == 'MESH']))
    g = carregar(0, formato, vareta, "completa")
    # 17/10 (Eduardo: "arruma o cabresto"): na bancada a pipa está deitada — o cabresto cai em cima do papel (como na rasgada da 2.1)
    col = g["pipa"]("C_", None, None, [0, 1, 2], (0, 0, 0), semente=1, cabresto_deitado=True)
    partes.append(juntar("Papel", [o for o in col.objects if "_papel" in o.name or "_aba_" in o.name]))
    partes.append(juntar("Cabresto", [o for o in col.objects if "cabresto" in o.name]))
    partes.append(juntar("Rabiola", [o for o in col.objects if "rabiola" in o.name]))
    return partes

SO = globals().get("SO")
COMBOS = [("classica", "grossa"), ("comprida", "fina"), ("comprida", "grossa"), ("raia", "fina"), ("raia", "grossa")]
if SO == "classica_fina" or SO is None:
    for lod in (0, 1, 2):
        objs = pipa_lod("classica", "fina", lod); exportar(f"Pipa_LOD{lod}.glb", objs); print("  tris", tris(objs))
if SO == "montagem":
    for f, v in [("classica", "fina")] + COMBOS:
        objs = montagem(f, v); exportar(f"Pipa_{f}_{v}_Montagem.glb", objs); print("  tris", tris(objs))
if SO is None:
    for f, v in COMBOS:
        for lod in (0, 1, 2):
            objs = pipa_lod(f, v, lod); exportar(f"Pipa_{f}_{v}_LOD{lod}.glb", objs); print("  tris", tris(objs))
    for f, v in [("classica", "fina")] + COMBOS:
        objs = montagem(f, v); exportar(f"Pipa_{f}_{v}_Montagem.glb", objs); print("  tris", tris(objs))
limpar()
print(sorted(os.listdir(OUT)))
