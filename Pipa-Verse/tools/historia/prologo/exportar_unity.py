# Exporta os quartos APROVADOS (15/10/2026) para o Unity: um .glb por quarto, modificadores aplicados (vãos recortados,
# chanfros, espessura dos panos). Origem de cada quarto = canto do piso (x0, y0, 0), para o Unity posicionar o cenário.
import bpy, os
from mathutils import Vector
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\Prologo"
for o in bpy.data.objects:
    if "_corte" in o.name or o.name == "Sol_Preview":
        o.hide_set(True)
    else:
        o.hide_set(False)
for nome, x0 in (("Quarto_Crianca", 0.0), ("Quarto_Adulto", 6.0)):
    col = bpy.data.collections[nome]
    bpy.ops.object.select_all(action="DESELECT")
    sel = [o for o in col.all_objects if not ("_corte" in o.name)]
    # leva o quarto para a origem só durante a exportação
    raizes = [o for o in sel if o.parent is None]
    for o in raizes: o.location.x -= x0
    for o in sel: o.select_set(True)
    bpy.context.view_layer.objects.active = sel[0]
    caminho = os.path.join(DEST, nome + ".glb")
    bpy.ops.export_scene.gltf(filepath=caminho, use_selection=True, use_visible=True, export_apply=True,
                              export_format="GLB", export_yup=True, export_image_format="AUTO", export_lights=False, export_cameras=False)
    for o in raizes: o.location.x += x0
    print(nome, len(sel), "objetos ->", caminho, round(os.path.getsize(caminho) / 1e6, 1), "MB")
bpy.ops.object.select_all(action="DESELECT")
