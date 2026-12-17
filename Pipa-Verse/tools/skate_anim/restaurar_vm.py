# 18/10/2026 — Desfaz a suavização que estragou (pé fora do lugar): traz de volta do backup de antes dela todas as vm_* do corpo.
import bpy
BK = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\skate_genies_antes_suavizar_2026-10-18.blend"
with bpy.data.libraries.load(BK, link=False) as (src, dst):
    dst.actions = [n for n in src.actions if n.startswith("vm_") and not n.endswith("_skate")]
for a in dst.actions:
    nome = a.name.rsplit(".", 1)[0] if a.name[-4:-3] == "." and a.name[-3:].isdigit() else a.name
    velho = bpy.data.actions.get(nome)
    if velho and velho != a: velho.user_remap(a); bpy.data.actions.remove(velho)
    a.name = nome; a.use_fake_user = True
print("restauradas", len(dst.actions))
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
