import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
cena = bpy.context.scene; rig = bpy.data.objects['Digo_novo_rig']
for q in [1, 24, 60, 125, 150, 195, 222]:
    cena.frame_set(q)
    c = rig.matrix_world @ rig.pose.bones['Head'].head
    fl.render(f'pv_{q:03d}', (c.x, c.y - 0.05, c.z + 0.12), .5, 15, 3, lente=50, res=(800, 800))
cena.frame_set(1)
fl.render('pv_corpo', (0, 0, .85), 2.4, 25, 5, res=(900, 1100))
