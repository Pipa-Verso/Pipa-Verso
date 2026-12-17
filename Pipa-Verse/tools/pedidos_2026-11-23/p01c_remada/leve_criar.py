# P01c: arquivo de TRABALHO LEVE (memória: a vigia para tudo com o arquivo de aprovação inteiro aberto, 3,2 GB). Traz do arquivo de
# aprovação só o avatar calçado, o skate e as ações da remada/andar; a cadeia roda aqui e o resultado volta para o arquivo de
# aprovação no fim (leve_devolver.py).
import bpy
ORIG = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\APROVAR_skate_remada_2026-11-23.blend"
LEVE = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\APROVAR_skate_remada_2026-11-23_trabalho_leve.blend"
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
OBJ = ['Genies', 'Default', 'unified-face', 'Tenis_P01c', 'Skate', 'Skating_Board', 'Wheels2', 'Wheels4', 'Wheels5', 'Wheels6']
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    dst.objects = [n for n in src.objects if n in OBJ]
    dst.actions = [n for n in src.actions if n.startswith(("xl_remar", "xl_andar")) and "ANTES_PES" not in n]
sc = bpy.context.scene
for o in dst.objects:
    if o and o.name not in sc.collection.objects: sc.collection.objects.link(o)
for a in dst.actions:
    if a: a.use_fake_user = True
sc.render.fps = 30; sc.frame_start = 0; sc.frame_end = 41
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']
if G.animation_data is None: G.animation_data_create()
if SK.animation_data is None: SK.animation_data_create()
G.animation_data.action = bpy.data.actions['xl_remar_v2']; SK.animation_data.action = bpy.data.actions['xl_remar_v2_skate']
bpy.ops.wm.save_as_mainfile(filepath=LEVE)
print("leve:", bpy.data.filepath, "objetos", sorted(o.name for o in bpy.data.objects), "ações", len(bpy.data.actions), "G", tuple(G.location), "SK_M0" in SK.keys(), [(m.type, m.show_viewport) for m in bpy.data.objects['Default'].modifiers])
