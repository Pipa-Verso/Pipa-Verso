import bpy
SRC = "D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/gestos_genies_todos_aprovados_2026-10-09.blend"
with bpy.data.libraries.load(SRC, link=False) as (src, dst):
    print(len(src.objects), list(src.objects)[:80])
