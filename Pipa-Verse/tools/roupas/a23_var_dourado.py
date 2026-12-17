CORES_AGORA=['dourado']
import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import texturas, ali_23 as A; [importlib.reload(m) for m in (texturas, A)]
for cor in CORES_AGORA:
    for tipo, col, kw in (('Vestido', 'A2_Vestido', dict(z_ziper=0.98)), ('Short', 'A2_Short', dict(larg=0.006))):
        nome = f'A2_{tipo}_{cor}'
        if not bpy.data.objects.get(nome):
            src = bpy.data.objects[f'A2_{tipo}_roxo']; o = src.copy(); o.data = src.data.copy(); o.name = nome; o.data.name = nome
            o.data.materials.clear(); bpy.data.collections[col].objects.link(o)
        A.fazer_paete(nome, A.cfg_cor(cor, **kw))
    bpy.ops.wm.save_mainfile()
