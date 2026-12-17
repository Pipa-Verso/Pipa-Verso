import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy"); import foto_lib as fl; importlib.reload(fl)
ob = [bpy.data.objects[n] for n in ['corpo_shape_12345', 'corpo_shape_777', 'cabeca_shape_12345', 'cabeca_shape_777']]
for i, o in enumerate(ob): o.location = (i * 2.3, 0, 0)
w, a = fl.area3d(); sp = a.spaces.active; sp.shading.light = 'STUDIO'; sp.shading.color_type = 'MATERIAL'
for i, o in enumerate(ob):
    for oo in ob: oo.hide_set(oo is not o)
    c = o.matrix_world.translation
    fl.render('h_' + o.name + '_frente', (c.x, c.y, c.z), 3.6, 0, 0, modo='SOLID', lente=50, res=(1000, 1000))
    fl.render('h_' + o.name + '_lado', (c.x, c.y, c.z), 3.6, 90, 0, modo='SOLID', lente=50, res=(1000, 1000))
    fl.render('h_' + o.name + '_tres4', (c.x, c.y, c.z), 3.6, 35, 8, modo='SOLID', lente=50, res=(1000, 1000))
for oo in ob: oo.hide_set(False)
