# 4 gatos lado a lado (mesma malha, material por objeto) para comparar as pelagens. Coleção Gato_variacoes.
import bpy
from mathutils import Vector, Matrix
col = bpy.data.collections.get("Gato_variacoes") or bpy.data.collections.new("Gato_variacoes")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
base = bpy.data.materials["SHD_frip"]; olho = bpy.data.materials["SHD_eye"]
def mat_pelo(nome, img):
    m = bpy.data.materials.get("Pelo_" + nome) or base.copy(); m.name = "Pelo_" + nome
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image and n.image.name == "Image_1": n.image = bpy.data.images[img]
    return m
def mat_olho(nome, img):
    m = bpy.data.materials.get("Olho_" + nome) or olho.copy(); m.name = "Olho_" + nome
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE': n.image = bpy.data.images[img]
    return m
g = bpy.data.objects["Gato"]; oE = bpy.data.objects["Olho_E"]; oD = bpy.data.objects["Olho_D"]
VAR = [("Laranjado", "Gato_Laranjado", "Image_0"), ("Branco", "Gato_Branco", "Image_0"), ("Preto", "Gato_Preto", "Image_0"), ("Siames", "Gato_Siames", "Olho_Azul")]
for i, (nome, img, imo) in enumerate(VAR):
    dx = Matrix.Translation(Vector(((i - 1.5) * 0.30, 0, 0)))
    c = g.copy(); c.name = "Gato_" + nome; col.objects.link(c); c.matrix_world = dx @ g.matrix_world
    c.material_slots[0].link = 'OBJECT'; c.material_slots[0].material = mat_pelo(nome, img)
    for oo in (oE, oD):
        e = oo.copy(); e.name = oo.name + "_" + nome; col.objects.link(e); e.matrix_world = dx @ oo.matrix_world
        e.material_slots[0].link = 'OBJECT'; e.material_slots[0].material = mat_olho(nome, imo)
bpy.data.collections["Gato"].hide_viewport = True
bpy.ops.wm.save_mainfile()
OVERLAYS = False; SHADING = 'MATERIAL'
for v, nm in (("rosto34", "var_rosto34"), ("lado", "var_lado")):
    COL="Gato_variacoes"; VISTA=v; NOME=nm; OBJS=["Gato_" + x[0] for x in VAR]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
