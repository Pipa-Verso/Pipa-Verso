# 16/10/2026 (pedido do Eduardo: "monte todas as que eu mandei fazer agora em um único arquivo"): junta no
# golpes_genies_TODAS_GTA4_2026-10-16.blend (cópia do de reações) as ações dos outros .blend de trabalho desta leva.
# Só ACRESCENTA ações que ainda não existem aqui (as aprovadas não são tocadas). Lista tudo no fim e salva.
import bpy, os
BL = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender"
ORIGENS = ["golpes_genies_gta4_reacoes_2026-10-15.blend", "golpes_genies_gta4_levantar_brucos_2026-10-15.blend", "golpes_genies_moradores_2026-10-16.blend"]
antes = set(bpy.data.actions.keys())
for arq in ORIGENS:
    with bpy.data.libraries.load(os.path.join(BL, arq), link=False) as (src, dst):
        novas = [a for a in src.actions if a not in bpy.data.actions]
        dst.actions = novas
    print("de", arq, "->", novas)
for a in bpy.data.actions: a.use_fake_user = True          # nenhuma ação some ao salvar
print("ACOES:", sorted(bpy.data.actions.keys()))
bpy.ops.wm.save_mainfile()
print("SALVO", bpy.data.filepath)
