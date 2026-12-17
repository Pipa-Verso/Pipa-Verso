# 18/10/2026 — Traz de volta do backup (antes da correção das pernas) as ações do corpo listadas em RESTAURAR (o _skate não muda).
import bpy
BK = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\skate_genies_antes_destorcer_2026-10-18.blend"
with bpy.data.libraries.load(BK, link=False) as (src, dst):
    dst.actions = [n for n in src.actions if n in RESTAURAR]
for a in dst.actions:
    nome = [n for n in RESTAURAR if a.name.startswith(n)][0]
    velho = bpy.data.actions.get(nome)
    if velho and velho != a: velho.user_remap(a); bpy.data.actions.remove(velho)
    a.name = nome; a.use_fake_user = True; print("restaurada", a.name)
