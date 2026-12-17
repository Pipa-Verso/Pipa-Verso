# P01c 24/11: no arquivo LEVE, troca entrada e saída v2 (corpo + shape) e o andar pelos do arquivo de aprovação (versão das
# 10:19). Descarta o pouso no q9 e os pés cravados. Depois disto as 8 ações v2 do leve são as do arquivo de aprovação.
import bpy
OFI = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\APROVAR_skate_remada_2026-11-23.blend"
assert bpy.data.filepath.endswith("_trabalho_leve.blend"), bpy.data.filepath
NOMES = [b + s for b in ("xl_remar_v2", "xl_remar_entra_v2", "xl_remar_sai_v2", "xl_andar_v2") for s in ("", "_skate")]
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']
G.animation_data.action = bpy.data.actions['xl_remar_APROVADA']; SK.animation_data.action = bpy.data.actions['xl_remar_APROVADA_skate']
for n in NOMES:
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
with bpy.data.libraries.load(OFI, link=False) as (src, dst):
    falta = [n for n in NOMES if n not in src.actions]; assert not falta, falta
    dst.actions = list(NOMES)
for a in dst.actions: a.use_fake_user = True
for o, n in ((G, 'xl_remar_v2'), (SK, 'xl_remar_v2_skate')):
    o.animation_data.action = bpy.data.actions[n]
    if o.animation_data.action_slot is None: o.animation_data.action_slot = bpy.data.actions[n].slots[0]
print("ações v2 das 10:19 no leve:", sorted(a.name for a in dst.actions))
