import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; R.data.display_type = 'OCTAHEDRAL'; R.show_in_front = True
for o in bpy.context.view_layer.objects: o.select_set(False)
foto_lib.foto_ossos("01_rig_frente", (0, 0, 0.82), 2.4, 0, 0)
foto_lib.foto_ossos("01_rig_lado", (0, 0, 0.82), 2.4, 90, 0)
foto_lib.foto_ossos("01_rig_braco", (0.45, 0, 1.18), 0.9, 0, 0)
