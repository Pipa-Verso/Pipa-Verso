import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy"); import foto_lib as fl; importlib.reload(fl)
ob = [bpy.data.objects[n] for n in ['corpo_shape_12345', 'corpo_shape_777']]
for o in bpy.data.objects: o.hide_set(o not in ob)
for o in ob:
    for oo in ob: oo.hide_set(oo is not o)
    c = o.matrix_world.translation
    fl.render('z_' + o.name + '_frente', (c.x, 0, c.z), 1.5, 0, 0, modo='SOLID', lente=50, res=(1000, 1000))
    fl.render('z_' + o.name + '_tres4', (c.x, 0, c.z), 1.5, 35, 8, modo='SOLID', lente=50, res=(1000, 1000))
    fl.render('z_' + o.name + '_costas', (c.x, 0, c.z), 1.5, 180, 0, modo='SOLID', lente=50, res=(1000, 1000))
    fl.render('z_' + o.name + '_rosto', (c.x, 0, c.z + 0.72), 0.5, 15, 3, modo='SOLID', lente=50, res=(1000, 1000))
for oo in bpy.data.objects: oo.hide_set(False)
