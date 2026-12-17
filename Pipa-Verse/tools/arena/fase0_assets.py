# Traz (append) malhas reaproveitáveis do mapa aprovado para a coleção _Biblioteca, enfileiradas fora do mapa (X 400+)
import bpy, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L; importlib.reload(L)
REF = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
QUERO_MALHAS = ["palmeira", "palmeira.001", "palmeira.002", "palmeira.003", "PosteGLB_Simples", "PosteGLB_ComCaixa",
                "Mata_SM_FoliageBush_01_5497_lite", "Mata_SM_Bush_01_5512_lite",
                "AbGLB_porta_predio", "AbGLB_porta_loja", "AbGLB_janela_predio", "AbGLB_janela_casa", "AbGLB_porta_sacada",
                "PlantaGLB_fejka", "PlantaGLB_monstera_lite", "PlantaGLB_yucca_lite", "PlantaGLB_dypsis", "PlantaGLB_strelitzia_lite"]
QUERO_OBJ = ["arvore_palmeira", "arvore_media", "arvore_grande", "Trave_1", "Degrau_C778"]
with bpy.data.libraries.load(REF, link=False) as (src, dst):
    dst.meshes = [m for m in QUERO_MALHAS if m in src.meshes]
    dst.objects = [o for o in QUERO_OBJ if o in src.objects]
col = L.colecao("_Biblioteca")
x = 400.0
for me in dst.meshes:
    if me is None: continue
    ob = bpy.data.objects.new("Bib_" + me.name, me); col.objects.link(ob)
    ob.location = (x, 0, 0); x += max(4.0, me.dimensions.x if hasattr(me, 'dimensions') else 4.0) + 2
    d = ob.dimensions
    bb = [v.co for v in me.vertices]
    zs = [v.z for v in bb]; xs = [v.x for v in bb]; ys = [v.y for v in bb]
    print(f"{me.name:36s} dim {d.x:6.2f} {d.y:6.2f} {d.z:6.2f}  x {min(xs):6.2f}..{max(xs):6.2f} y {min(ys):6.2f}..{max(ys):6.2f} z {min(zs):6.2f}..{max(zs):6.2f} tris~{len(me.polygons)} mats {[m.name for m in me.materials][:4]}")
for ob in dst.objects:
    if ob is None: continue
    col.objects.link(ob); ob.parent = None
    ob.location = (x, 0, 0); x += 8
    bpy.context.view_layer.update()
    print(f"OBJ {ob.name:30s} tipo {ob.type} dim {ob.dimensions.x:6.2f} {ob.dimensions.y:6.2f} {ob.dimensions.z:6.2f} filhos {len(ob.children)} malha {ob.data.name if ob.data else '-'} mats {[m.name for m in ob.data.materials][:3] if ob.data else ''}")
    for c in ob.children:
        print("   filho", c.name, c.type, [round(v, 2) for v in c.dimensions])
L.enquadrar((x / 2 + 200, 0, 5), x / 2 + 40, 70, 0)
