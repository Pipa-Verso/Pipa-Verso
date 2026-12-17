# P01c: devolve ao arquivo de aprovação as 4 ações v2 (corpo + shape) refeitas no arquivo de trabalho leve. Rodar com o arquivo de
# aprovação aberto; depois finalizar.py (deixa xl_remar_v2 na tela, quadro 32, e salva).
import bpy
LEVE = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\APROVAR_skate_remada_2026-11-23_trabalho_leve.blend"
assert bpy.data.filepath.endswith("APROVAR_skate_remada_2026-11-23.blend"), bpy.data.filepath
NOMES = [b + s for b in globals().get("BASES", ("xl_remar_v2", "xl_remar_entra_v2", "xl_remar_sai_v2", "xl_andar_v2")) for s in ("", "_skate")]
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']
G.animation_data.action = bpy.data.actions['xl_remar_APROVADA']; SK.animation_data.action = bpy.data.actions['xl_remar_APROVADA_skate']
for n in NOMES:
    a = bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
with bpy.data.libraries.load(LEVE, link=False) as (src, dst):
    falta = [n for n in NOMES if n not in src.actions]; assert not falta, falta
    dst.actions = list(NOMES)
for a in dst.actions:
    a.use_fake_user = True
    slot_alvo = 'Genies' if not a.name.endswith('_skate') else 'Skate'
print("devolvidas:", sorted(a.name for a in dst.actions), [(a.name, [s.name_display for s in a.slots]) for a in dst.actions][:2])
G.animation_data.action = bpy.data.actions['xl_remar_v2']
if G.animation_data.action_slot is None: G.animation_data.action_slot = bpy.data.actions['xl_remar_v2'].slots[0]
SK.animation_data.action = bpy.data.actions['xl_remar_v2_skate']
if SK.animation_data.action_slot is None: SK.animation_data.action_slot = bpy.data.actions['xl_remar_v2_skate'].slots[0]
bpy.context.scene.frame_set(32); bpy.context.view_layer.update()
print("ok", G.animation_data.action.name, G.animation_data.action_slot, SK.animation_data.action.name, SK.animation_data.action_slot, tuple(round(c, 4) for c in SK.location))
