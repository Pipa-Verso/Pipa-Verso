# P01c 24/11: no arquivo LEVE, troca o andar v2 (corpo + shape) pelo do arquivo de aprovação (é o final; o do leve tinha recebido um
# retoque de 0,2° em 2 quadros que não foi adotado). Depois disto as 8 ações v2 do leve são idênticas às do arquivo de aprovação.
import bpy
OFI = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\APROVAR_skate_remada_2026-11-23.blend"
assert bpy.data.filepath.endswith("_trabalho_leve.blend"), bpy.data.filepath
NOMES = ["xl_andar_v2", "xl_andar_v2_skate"]; G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']
G.animation_data.action = bpy.data.actions['xl_remar_v2']; SK.animation_data.action = bpy.data.actions['xl_remar_v2_skate']
for n in NOMES:
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
with bpy.data.libraries.load(OFI, link=False) as (src, dst):
    dst.actions = list(NOMES)
for a in dst.actions: a.use_fake_user = True
print("andar do arquivo de aprovação no leve:", sorted(a.name for a in dst.actions))
