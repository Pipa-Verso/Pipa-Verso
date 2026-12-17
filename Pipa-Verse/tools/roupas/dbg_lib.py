import bpy
p = r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/gari_varrer_2026-10-29.blend"
with bpy.data.libraries.load(p, link=False) as (src, dst):
    print('LIB objs', src.objects[:60]); print('LIB acoes', src.actions); print('LIB arms', src.armatures)
