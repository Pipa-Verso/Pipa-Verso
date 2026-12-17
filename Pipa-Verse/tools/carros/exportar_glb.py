# Exporta cada veículo (aprovado 05/10) para o Unity: Assets/PipaVerse/Veiculos/<Nome>/<Nome>.glb
# Raiz Veiculo_<Nome> na origem (frente +Y do Blender), carroceria, Pivo_DE/DD (esterço) > Roda_DE/DD, Roda_TE/TD (giro em X).
# Sem animação: no Unity o giro/esterço é calculado ao vivo (VeiculoRodas.cs) com a mesma conta da prévia aprovada.
# O raio de cada roda vai como propriedade extra ("raio") nos nós das rodas.
import bpy, os
from mathutils import Matrix
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Veiculos"
sc = bpy.context.scene; sc.frame_set(1)
for nome in ("Fusca", "Chevette", "Kia", "Onibus"):
    col = bpy.data.collections[nome]
    raiz = bpy.data.objects["Veiculo_" + nome]
    anims = {}
    for o in col.all_objects:
        if o.animation_data and o.animation_data.action: anims[o.name] = o.animation_data.action; o.animation_data.action = None
    raiz.location = (0, 0, 0); raiz.rotation_euler = (0, 0, 0)
    for o in col.all_objects:
        if o.name.startswith(nome + "_Pivo_") or "_Roda_" in o.name: o.rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()
    for o in bpy.context.selected_objects: o.select_set(False)
    ocultos = [o for o in col.all_objects if o.hide_get()]                      # LOD1 fica oculto na tela; exporta mesmo assim
    for o in ocultos: o.hide_set(False)
    for o in col.all_objects: o.select_set(True)
    os.makedirs(os.path.join(DEST, nome), exist_ok=True)
    arq = os.path.join(DEST, nome, nome + ".glb")
    bpy.ops.export_scene.gltf(filepath=arq, export_format='GLB', use_selection=True, export_animations=False, export_extras=True,
                              export_yup=True, export_apply=False)
    for n, act in anims.items(): bpy.data.objects[n].animation_data.action = act
    for o in ocultos: o.hide_set(True)
    print(nome, "->", arq, round(os.path.getsize(arq) / 1e6, 1), "MB")
sc.frame_set(1)
