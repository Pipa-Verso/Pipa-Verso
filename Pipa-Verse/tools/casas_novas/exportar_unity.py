# Casas novas (APROVADAS 16/10/2026): exporta cada modelo-base (escala real, peças pesadas já reduzidas,
# Lotérica com a marca fictícia) como .glb para o Unity. As variantes de cor NÃO viram .glb: o Unity cria
# o material da parede de cada variante (imagens de cenarios/Casas/variantes ou só a cor), sem duplicar texturas.
# Também grava casas_variantes.json com o material de parede e a cor/imagem de cada variante.
import bpy, os, json, shutil

R = r"D:\Pipa Verse\Pipa-Verse"
DEST = os.path.join(R, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "CasasNovas")
os.makedirs(os.path.join(DEST, "Variantes"), exist_ok=True)
MODELOS = ["Vila_Casa1", "Vila_Casa2", "Vila_Casa3", "Galpao", "Loterica", "Mecanica", "Predio1", "Praca_Casa1", "Praca_Casa2"]
CORES = [None, "#e8836b", "#f2c14e", "#9cc9e6", "#b8d08d", "#e9a3a0"]
PAREDES = {"Vila_Casa1": "Materiais.002", "Vila_Casa2": "Materiais.017", "Vila_Casa3": "parede_fachada", "Praca_Casa1": "Concrete"}
lcs = {lc.name: lc for lc in bpy.context.view_layer.layer_collection.children}
for m in MODELOS:
    lc = lcs["MOD_" + m]; lc.exclude = False
    bpy.context.view_layer.update()
    raiz = bpy.data.objects["CASA_" + m]
    loc = raiz.location.copy(); raiz.location = (0, 0, 0)
    bpy.ops.object.select_all(action="DESELECT")
    for o in [raiz] + list(raiz.children_recursive):
        o.hide_set(False); o.select_set(True)
    caminho = os.path.join(DEST, m + ".glb")
    bpy.ops.export_scene.gltf(filepath=caminho, use_selection=True, export_apply=True, export_format="GLB", export_yup=True,
                              export_image_format="AUTO", export_lights=False, export_cameras=False)
    raiz.location = loc; lc.exclude = True
    print(m, "->", round(os.path.getsize(caminho) / 1e6, 1), "MB")
var = {}
for m, mat in PAREDES.items():
    var[m] = {"material": mat, "variantes": {}}
    for k in range(1, len(CORES)):
        img = os.path.join(R, "cenarios", "Casas", "variantes", f"{m}_{mat}_v{k}.png")
        if os.path.exists(img):
            shutil.copy(img, os.path.join(DEST, "Variantes", os.path.basename(img)))
            var[m]["variantes"][k] = {"imagem": "Variantes/" + os.path.basename(img)}
        else:
            var[m]["variantes"][k] = {"cor": CORES[k]}
json.dump(var, open(os.path.join(DEST, "casas_variantes.json"), "w", encoding="utf-8"), indent=1)
print("variantes", {m: len(v["variantes"]) for m, v in var.items()})
