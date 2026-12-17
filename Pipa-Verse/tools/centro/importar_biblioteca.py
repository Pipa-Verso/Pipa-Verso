# Copia (append) malhas da referência 02_correcoes_0310.blend para a coleção Biblioteca_ref (fora da vista). Não altera a referência.
import bpy, re
from mathutils import Vector
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
QUER = ["PosteGLB_Simples", "PosteGLB_ComCaixa", "CaixaGLB", "AbGLB_porta_sacada", "AbGLB_porta_predio", "AbGLB_porta_loja",
        "AbGLB_janela_predio", "AbGLB_janela_casa", "AbGLB_janela2", "Box060_Bancos_0",
        "PlantaGLB_yucca_lite", "PlantaGLB_strelitzia_lite", "PlantaGLB_monstera_lite", "PlantaGLB_fejka", "PlantaGLB_dypsis",
        "Toldo_lona", "Toldo_estrutura"] + [f"Escada_{i}" for i in range(1461, 1467)] + [f"Corrimao_{i}" for i in range(1461, 1467)]
OBJ = ["palmeira", "palmeira.001", "palmeira.002", "palmeira.003", "arvore_palmeira", "arvore_media", "arvore_media2", "arvore_grande",
       "arvore_arvore_media", "arvore_arvore_grande", "EscadaLaje_2001", "EscadaFerro_3001", "Modelo_porta_sacada", "Modelo_janela2"]
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    dst.meshes = [m for m in QUER if m in src.meshes]
    dst.objects = [o for o in OBJ if o in src.objects]
bib = bpy.data.collections.get("Biblioteca_ref") or bpy.data.collections.new("Biblioteca_ref")
if bib.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(bib)
def dims(ob):
    bpy.context.view_layer.update()
    cs = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    return mn, mx
for me in dst.meshes:
    if me is None: continue
    ob = bpy.data.objects.new("Ref_" + me.name, me); bib.objects.link(ob)
    mn, mx = dims(ob); d = mx - mn
    print(f"malha {me.name:28s} tam {d.x:6.2f} {d.y:6.2f} {d.z:6.2f}  zmin {mn.z:6.2f}  tris~{len(me.polygons)}  mats {[m.name for m in me.materials if m][:4]}")
for ob in dst.objects:
    if ob is None: continue
    for c in list(ob.users_collection): c.objects.unlink(ob)
    bib.objects.link(ob); ob.parent = None
    ob.location = (0, 0, 0)
    for ch in ob.children:
        if ch.name not in bib.objects: bib.objects.link(ch)
    mn, mx = dims(ob); d = mx - mn
    tipo = ob.type
    print(f"objeto {ob.name:26s} {tipo:6s} tam {d.x:6.2f} {d.y:6.2f} {d.z:6.2f}  zmin {mn.z:6.2f} filhos {len(ob.children)} malha {ob.data.name if ob.data else '-'}")
lc = bpy.context.view_layer.layer_collection.children.get("Biblioteca_ref")
if lc: lc.exclude = True
