# Exporta cada Veiculo_<Nome> (carros sem marca, 16/10/2026) para Assets/PipaVerse/Veiculos/<Nome>/<Nome>.glb
# mesmo formato de tools/carros/exportar_glb.py: raiz na origem, frente +Y do Blender, Pivo_DE/DD > Roda_DE/DD, Roda_TE/TD
import bpy, os
DEST = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Veiculos"
SO = globals().get("SO")
for raiz in sorted([o for o in bpy.data.objects if o.name.startswith("Veiculo_")], key=lambda o: o.name):
    nome = raiz.name[8:]
    if SO and nome not in SO: continue
    loc = raiz.location.copy(); raiz.location = (0, 0, 0)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    objs = [raiz] + list(raiz.children_recursive)
    for o in objs:
        o.hide_set(False); o.select_set(True)
    os.makedirs(os.path.join(DEST, nome), exist_ok=True)
    arq = os.path.join(DEST, nome, nome + ".glb")
    bpy.ops.export_scene.gltf(filepath=arq, export_format="GLB", use_selection=True, export_animations=False, export_extras=True,
                              export_yup=True, export_apply=False)
    raiz.location = loc
    print(f"{nome}: {len(objs)} objetos, {sum(len(o.data.polygons) for o in objs if o.type == 'MESH')} faces -> {round(os.path.getsize(arq) / 1e6, 1)} MB")
bpy.ops.object.select_all(action="DESELECT")
