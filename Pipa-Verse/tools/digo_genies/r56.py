import bpy, sys, importlib, os, glob
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import roupas_digo as R; importlib.reload(R)
print(bpy.data.filepath)
for nome, cfg in (('Camiseta_Digo', R.CAMISETA), ('Bermuda_Digo', R.BERMUDA), ('Meia_Digo', R.MEIA), ('Tenis_Digo', R.TENIS)):
    o = bpy.data.objects[nome]
    for m in o.modifiers: m.show_viewport = m.show_render = False
    R.fazer(nome, cfg)
    for m in o.modifiers: m.show_viewport = m.show_render = True
    if nome.startswith('Tenis'):
        for p in o.data.polygons: p.use_smooth = True
for f in glob.glob(r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/*_Digo_*_antes.png"): os.remove(f)
bpy.ops.wm.save_mainfile()
