import bpy, os, sys
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
from ln_base import srgb
ORIG = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa"
for im in bpy.data.images:
    if im.filepath.startswith("//..") and not im.packed_file:
        im.filepath = os.path.normpath(os.path.join(ORIG, im.filepath[2:].replace("\\", os.sep)))
        print("caminho", im.name, im.filepath, os.path.exists(im.filepath))
for n in ("mata_folha_A", "mata_folha_B"):
    m = bpy.data.materials[n]; nt = m.node_tree
    tx = [x for x in nt.nodes if x.type == 'TEX_IMAGE'][0]; b = nt.nodes.get("Principled BSDF") or [x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    nt.links.new(tx.outputs["Alpha"], b.inputs["Alpha"])
    m.surface_render_method = 'DITHERED'; m.use_backface_culling = False
    print("alfa ligado", n)
# paredes: cor lisa saturada (sem multiplicar concreto); telhado bege; laje e piso em pedra clara
def tirar_textura(m):
    ns = m.node_tree.nodes
    for x in [x for x in ns if x.type in ('TEX_IMAGE', 'TEX_COORD', 'MAPPING', 'MIX')]: ns.remove(x)
for m in bpy.data.materials:
    if m.name.startswith("LN_Parede_"):
        tirar_textura(m); c = srgb(m.name[-6:])
        b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*c, 1); m.diffuse_color = (*c, 1)
m = bpy.data.materials["LN_Laje_telhado"]; c = srgb("a99f8c"); m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*c, 1); m.diffuse_color = (*c, 1)
import ln_detalhes
ln_detalhes.textura("LN_laje_piso", "pedra_calcada_cor.jpg", 2.4, "fff0dc")
ln_detalhes.textura("LN_piso", "pedra_calcada_cor.jpg", 2.0, "ffe8cc")
ln_detalhes.textura("LN_piso_escuro", "pedra_calcada_cor.jpg", 1.6, "ffd9b0")
ln_detalhes.textura("LN_calcada", "pedra_calcada_cor.jpg", 1.2, "fff4e6")
bpy.ops.wm.save_mainfile()
