# 17/10/2026: exporta a pipa realista APROVADA para o Unity (roda no Blender visível pela fila: bash bl.sh exportar_pipa.py 900).
# Usa as funções do gerar_pipa.py (mesma pipa). Gera em cenarios/pipa_realista/export:
#  - Pipa_LOD0.glb (a aprovada, de perto), Pipa_LOD1.glb e Pipa_LOD2.glb (mesma pipa e texturas, menos vértices, para longe)
#    Papel e rabiola com textura NEUTRA e materiais separados para o jogo tingir: Pipa_seda_cima, Pipa_seda_baixo,
#    Pipa_rabiola_0..2 (tiras alternadas). Cada glb tem 3 objetos: Papel, Armacao (varetas+linha+nós+amarração+cabresto), Rabiola.
#  - Pipa_Rasgada.glb (LOD0, com a textura própria verde e branca): a encomenda do conserto da missão 2.1.
# Eixos no Blender: frente da pipa = −Y, cima = +Z, ponta de baixo em z = 0,006.
import bpy, os

PASTA = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa"
OUT = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/export"
os.makedirs(OUT, exist_ok=True)
CODIGO = open(PASTA + "/gerar_pipa.py", encoding="utf-8").read()

def carregar(lod):
    g = {"__name__": "__fila__", "bpy": bpy, "MODO": "exportar", "LOD": lod}
    try: exec(compile(CODIGO, PASTA + "/gerar_pipa.py", "exec"), g)
    except SystemExit: pass
    return g

def juntar(nome, objs):
    objs = [o for o in objs if o is not None]
    for o in objs:
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            with bpy.context.temp_override(object=o, active_object=o):
                bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, selected_objects=objs):
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = nome; o.data.name = nome
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(o.data); bm.free()   # tangentes no glTF
    for p in o.data.polygons: p.use_smooth = True
    return o

def exportar(arquivo, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{arquivo}", export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_texcoords=True, export_normals=True, export_tangents=True,
                              export_materials='EXPORT', export_image_format='AUTO')

def montar(lod, prefixo, rasgada=False, neutra=True):
    g = carregar(lod)
    if neutra:
        TEXP = g["TEXP"]; material = g["material"]; img = g["img"]; N = g["N_PAPEL"]
        def papel(_):
            return tuple(material(f"Pipa_seda_{lado}", tex_cor=img(f"{TEXP}/papel_neutro_cor.png"), tex_rug=img(f"{TEXP}/papel_neutro_rug.png", False),
                                  tex_normal=N, forca_normal=0.6) for lado in ("cima", "baixo"))
        mats_rab = {}
        def plastico(k):
            if k not in mats_rab:
                mats_rab[k] = material(f"Pipa_rabiola_{k}", rug=0.3, tex_cor=img(f"{TEXP}/sacola_neutra_cor.png"), tex_normal=N, forca_normal=0.7, escala_n=(3, 3))
            return mats_rab[k]
        g["papel"] = papel; g["plastico"] = plastico
    col = g["pipa"](prefixo, None, None, [0, 1, 2] if neutra else [4, 2, 5], (0, 0, 0), rasgada=rasgada, semente=3 if rasgada else 1,
                    cabresto_deitado=rasgada)   # a rasgada aparece deitada no conserto (missão 2.1)
    objs = list(col.objects)
    papel_o = juntar("Papel", [o for o in objs if "_papel" in o.name or "_aba_" in o.name])
    rab = juntar("Rabiola", [o for o in col.objects if "rabiola" in o.name])
    arm = juntar("Armacao", [o for o in col.objects if o.type == 'MESH' and o.name not in ("Papel", "Rabiola")])
    tris = 0
    for o in (papel_o, arm, rab): tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
    return [papel_o, arm, rab], tris

SO = globals().get("SO")   # None = tudo; "rasgada" = só a pipa rasgada
for lod in ((0, 1, 2) if SO is None else ()):
    objs, tris = montar(lod, f"Pipa_LOD{lod}")
    exportar(f"Pipa_LOD{lod}.glb", objs)
    print(f"LOD{lod}: {tris} triângulos", [(o.name, [m.name for m in o.data.materials]) for o in objs])

if SO in (None, "rasgada"):
  objs, tris = montar(0, "PipaC_rasgada", rasgada=True, neutra=False)
  exportar("Pipa_Rasgada.glb", objs)
  print("Rasgada:", tris, "triângulos")
print(sorted(os.listdir(OUT)))

# ---- uma tira de rabiola sozinha (a rabiola em voo do jogo é física: cada laço é um objeto): nó na origem,
#      atravessada em X (13 cm), ao longo da linha em Z do Blender (= Y no Unity), mesma textura neutra de sacola
def tira_sozinha():
    g = carregar(0)
    import bmesh, math
    from mathutils import Vector, noise
    TEXP = g["TEXP"]; material = g["material"]; img = g["img"]; N = g["N_PAPEL"]
    col = bpy.data.collections.new("Tira"); bpy.context.scene.collection.children.link(col)
    m = material("Pipa_rabiola_0", rug=0.3, tex_cor=img(f"{TEXP}/sacola_neutra_cor.png"), tex_normal=N, forca_normal=0.7, escala_n=(3, 3))
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UV")
    nx, ny = 14, 4; grade = []
    lado, t, cima = Vector((1, 0, 0)), Vector((0, 0, 1)), Vector((0, -1, 0))
    for a in range(nx + 1):
        ua = a / nx * 2 - 1; larg = 0.034 * (0.18 + 0.82 * abs(ua) ** 0.6); fil = []
        for b in range(ny + 1):
            vb = b / ny - 0.5
            p = lado * (ua * 0.065) + t * (vb * larg) + t * (-0.012 * ua * ua)
            p += cima * (0.004 * noise.noise(Vector((ua * 6, vb * 6, 7))) + 0.006 * ua * math.sin(vb * 3))
            fil.append(bm.verts.new(p))
        grade.append(fil)
    for a in range(nx):
        for b in range(ny):
            f = bm.faces.new((grade[a][b], grade[a + 1][b], grade[a + 1][b + 1], grade[a][b + 1]))
            for l, (uu, vv) in zip(f.loops, ((a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1))): l[uvl].uv = (uu / nx, vv / ny * 0.4)
    bm.normal_update()
    o = g["objeto"]("Tira", bm, m, col)
    o.modifiers.new("espessura", 'SOLIDIFY').thickness = 0.0003
    no = [Vector((math.cos(a) * 0.0028, math.sin(a) * 0.0028, 0)) for a in [k / 12 * 2 * math.pi for k in range(13)]]
    n = g["linha_tubo"]("Tira_no", no, col, raio=0.0005, lados=6)
    return juntar("Tira", [o, n])

if SO is None: ot = tira_sozinha(); exportar("Pipa_Tira.glb", [ot]); print("Tira:", sum(len(p.vertices) - 2 for p in ot.data.polygons), "triângulos")
