import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
c = bpy.data.collections.get('Genies_kit')
if c:
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(c)
for b in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
    for x in list(b):
        if x.users == 0: b.remove(x)
import foto; importlib.reload(foto)
F = ['Corpo_F', 'Ref_camisa_social_F', 'Ref_calca_social_F', 'Ref_bone_F']
foto.ver('r2_ref_frente', F, 'frente')
foto.ver('r2_ref_34', F, '34')
foto.ver('r2_guias', ['Corpo_F', 'Genies_guias'], 'frente')
bpy.ops.wm.save_mainfile()
