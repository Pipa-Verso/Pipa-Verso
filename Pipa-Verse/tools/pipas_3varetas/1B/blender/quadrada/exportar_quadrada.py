# 11/11/2026 (agente 1B): SÓ DEPOIS DA APROVAÇÃO do Eduardo (Pipa_Quadrada_PARA_APROVAR_2026-11-11.blend). Exporta a pipa quadrada de
# 3 varetas para o Unity no mesmo padrão dos formatos aprovados (tools/historia/cap2/pipa/exportar_formatos.py), com o gerador da
# quadrada (tools/pipas_3varetas/1B/blender/quadrada/gerar_pipa.py). Sai em cenarios/pipa_realista/export_quadrada:
#  - Pipa_quadrada_<fina|grossa>_LOD0/1/2.glb (Papel, Armacao, Rabiola; materiais placeholder — o Unity acha cada peça pelo nome)
#  - Pipa_quadrada_<fina|grossa>_Montagem.glb (Soltas, Cruz, Armacao, Papel, Cabresto, Rabiola: a bancada da missão 2.2)
#  - Pipa_quadrada_Rasgada.glb (encomenda do conserto da 2.1; materiais com nome: PipaC_rasgada_seda, Pipa_vareta, Pipa_linha,
#    Pipa_sacola_4/2/5 — PipaRealista.Rasgada troca pelos do jogo)
# Roda no Blender visível pela fila (bash bl.sh exportar_quadrada.py 900).
import bpy, os, bmesh
GER = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/blender/quadrada/gerar_pipa.py"
OUT = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/export_quadrada"
os.makedirs(OUT, exist_ok=True)
CODIGO = open(GER, encoding="utf-8").read()

def limpar():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    for b in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for x in list(b):
            if x.users == 0: b.remove(x)

def carregar(lod, vareta, etapa="completa", rasgada=False):
    g = {"__name__": "__fila__", "bpy": bpy, "MODO": "exportar", "LOD": lod, "SEM_LIMPAR": True,
         "FORMATO": "quadrada", "VARETA": vareta, "ETAPA": etapa}
    try: exec(compile(CODIGO, GER, "exec"), g)
    except SystemExit: pass
    mats = {}
    def m(nome):
        if nome not in mats: mats[nome] = bpy.data.materials.new(nome)
        return mats[nome]
    if rasgada:
        g["papel"] = lambda _p: (m("PipaC_rasgada_seda"), m("PipaC_rasgada_seda"))
        g["plastico"] = lambda k: m(f"Pipa_sacola_{k}")
    else:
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
    # 11/11/2026 (1C): o join junta tudo em objs[0]; ler view_layer.objects.active devolvia um objeto já removido quando o .blend
    # foi aberto no mesmo script da fila (ReferenceError "StructRNA of type Object has been removed" no exportar()).
    o = objs[0]; o.name = nome; o.data.name = nome
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(o.data); bm.free()
    for p in o.data.polygons: p.use_smooth = True
    return o

def exportar(arquivo, objs, com_nomes=False):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    kw = dict(export_materials='EXPORT', export_image_format='NONE') if com_nomes else dict(export_materials='PLACEHOLDER')
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{arquivo}", export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_texcoords=True, export_normals=True, export_tangents=True, **kw)
    print(arquivo, round(os.path.getsize(f"{OUT}/{arquivo}") / 1e6, 2), "MB", sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons), "tri")

def pipa_lod(vareta, lod):
    limpar(); g = carregar(lod, vareta)
    col = g["pipa"]("P", None, None, [0, 1, 2], (0, 0, 0), semente=1)
    return [juntar("Papel", [o for o in col.objects if "_papel" in o.name or "_aba_" in o.name]),
            juntar("Armacao", [o for o in col.objects if o.type == 'MESH' and o.name not in ("Papel", "Rabiola") and "rabiola" not in o.name and "_papel" not in o.name and "_aba_" not in o.name]),
            juntar("Rabiola", [o for o in col.objects if "rabiola" in o.name])]

def montagem(vareta):
    limpar(); partes = []
    for etapa, nome in (("varetas", "Soltas"), ("cruz", "Cruz"), ("armacao", "Armacao")):
        g = carregar(0, vareta, etapa)
        col = g["pipa"](nome + "_", None, None, [0, 1, 2], (0, 0, 0), semente=1)
        partes.append(juntar(nome, [o for o in col.objects if o.type == 'MESH']))
    g = carregar(0, vareta, "completa")
    col = g["pipa"]("C_", None, None, [0, 1, 2], (0, 0, 0), semente=1, cabresto_deitado=True)
    partes.append(juntar("Papel", [o for o in col.objects if "_papel" in o.name or "_aba_" in o.name]))
    partes.append(juntar("Cabresto", [o for o in col.objects if "cabresto" in o.name]))
    partes.append(juntar("Rabiola", [o for o in col.objects if "rabiola" in o.name]))
    return partes

for v in ("fina", "grossa"):
    for lod in (0, 1, 2): exportar(f"Pipa_quadrada_{v}_LOD{lod}.glb", pipa_lod(v, lod))
    exportar(f"Pipa_quadrada_{v}_Montagem.glb", montagem(v))
limpar(); g = carregar(0, "fina", rasgada=True)
col = g["pipa"]("PipaC_rasgada_quadrada", None, None, [4, 2, 5], (0, 0, 0), rasgada=True, semente=3, cabresto_deitado=True)
exportar("Pipa_quadrada_Rasgada.glb", [juntar("Papel", [o for o in col.objects if "_papel" in o.name or "_aba_" in o.name]),
                                       juntar("Armacao", [o for o in col.objects if o.type == 'MESH' and o.name not in ("Papel", "Rabiola") and "rabiola" not in o.name and "_papel" not in o.name and "_aba_" not in o.name]),
                                       juntar("Rabiola", [o for o in col.objects if "rabiola" in o.name])], com_nomes=True)
limpar()
print(sorted(os.listdir(OUT)))
