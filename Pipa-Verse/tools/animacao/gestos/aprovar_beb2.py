import bpy
a = bpy.data.objects['Lata'].animation_data.action; c = a.copy(); c.name = 'lata_objeto_APROVADA'; c.use_fake_user = True
bpy.ops.wm.save_mainfile(); print("ok", c.name)
