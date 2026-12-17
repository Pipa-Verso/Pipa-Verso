import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
for idp, col in (('WardrobeGear/9254e73d30b6bda5', 'A2_Ref_tank'), ('WardrobeGear/rech2NbEngAK7gp57', 'A2_Ref_shiny'),
                 ('WardrobeGear/b0b7ace895beac01', 'A3_Ref_crop'), ('WardrobeGear/recoB36MiLVqIG2v4', 'A3_Ref_saia')):
    objs = ip.importar(idp, col, False)
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
foto.hdri()
for col in ('A2_Ref_tank', 'A2_Ref_shiny', 'A3_Ref_crop', 'A3_Ref_saia'):
    foto.ver('a23_' + col, ['Corpo_F', col], 'frente', perto=((0, 0, 0.85), 1.3))
    foto.ver('a23_' + col + '_lado', ['Corpo_F', col], '34', perto=((0, 0, 0.85), 1.3))
