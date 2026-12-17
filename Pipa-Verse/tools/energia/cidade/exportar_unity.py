# [19/10/2026] Rede elétrica -> Unity: um .glb por grupo (Postes, Fiacao, Ramais, Linha_Transmissao, Subestacao) em
# Assets/PipaVerse/Cenario/RedeEletrica. Coordenadas do mundo (X = x Unity, Y = z Unity): no Unity a raiz gira 180° em Y
# (o glTFast troca o sinal de x e o glTF troca Y/Z), o que devolve (x, altura, z) certinho. Os postes compartilham 6 malhas.
import bpy, os
SAI = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\RedeEletrica"
os.makedirs(SAI, exist_ok=True)
vl = bpy.context.view_layer
for nome in ("Postes", "Fiacao", "Ramais", "Linha_Transmissao", "Subestacao"):
    c = bpy.data.collections[nome]
    for o in vl.objects: o.select_set(False)
    obs = [o for o in c.all_objects]
    for o in obs: o.select_set(True)
    vl.objects.active = obs[0]
    arq = os.path.join(SAI, "RE_" + nome + ".glb")
    bpy.ops.export_scene.gltf(filepath=arq, export_format='GLB', use_selection=True, export_apply=True, export_yup=True,
                              export_materials='EXPORT', export_image_format='JPEG', export_extras=True, export_cameras=False, export_lights=False)
    print(nome, len(obs), "objetos ->", os.path.getsize(arq) // 1024, "KB")
for o in vl.objects: o.select_set(False)
