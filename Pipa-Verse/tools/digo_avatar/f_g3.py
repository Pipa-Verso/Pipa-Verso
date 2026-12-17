import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
for o in bpy.data.collections['Genies_base'].objects:
    if o.type=='MESH' and o.data.shape_keys:
        for k in o.data.shape_keys.key_blocks: k.value = 0.0
fl.render('frente_genies2', (1.2, 0.0, 1.32), 0.75, 0, 0, modo='SOLID', lente=80, res=(800,800))
fl.render('perfil_genies2', (1.2, 0.0, 1.32), 0.75, 90, 0, modo='SOLID', lente=80, res=(800,800))
