# [19/10/2026] Enfeites (aprovados) -> Unity: RE_Tenis.glb e RE_Rabiolas.glb (texturas do tênis reduzidas a 1024 px)
import bpy, os
SAI = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\RedeEletrica"
for me_ in ("Tenis_Esquerdo", "Tenis_Direito"):
    for m in bpy.data.meshes[me_].materials:
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image and max(n.image.size) > 1024:
                w, h = n.image.size; f = 1024 / max(w, h); n.image.scale(int(w * f), int(h * f)); print("textura", n.image.name, w, "->", int(w * f))
vl = bpy.context.view_layer
for nome, arq in (("Tenis_nos_fios", "RE_Tenis.glb"), ("Rabiolas_nos_fios", "RE_Rabiolas.glb")):
    for o in vl.objects: o.select_set(False)
    obs = list(bpy.data.collections[nome].all_objects)
    for o in obs: o.select_set(True)
    vl.objects.active = obs[0]
    p = os.path.join(SAI, arq)
    bpy.ops.export_scene.gltf(filepath=p, export_format='GLB', use_selection=True, export_apply=True, export_yup=True,
                              export_materials='EXPORT', export_image_format='JPEG', export_extras=True)
    print(arq, len(obs), "objetos", os.path.getsize(p) // 1024, "KB")
