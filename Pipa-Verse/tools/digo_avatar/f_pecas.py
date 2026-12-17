import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
P = 'pc4'
rig = bpy.data.objects['Digo_novo_rig']; rig.data.pose_position = 'REST'; rig.hide_set(True)
bpy.data.objects['Digo_novo_malha'].hide_set(True)
for o in bpy.data.collections['Digo_avatar'].objects: o.hide_set(o.name in ('D_cilios', 'D_sobrancelha'))
for nome, alvo, d, yaw, pit in [('frente', (0,0,.82), 2.4, 0, 0), ('tras', (0,0,.82), 2.4, 180, 0), ('lado', (0,0,.82), 2.4, 90, 0),
                                ('rosto', (0,-.05,1.43), .55, 20, 5), ('cabeca_tras', (0,0,1.45), .6, 160, 15), ('pes', (0,-.05,.12), .8, 25, 15),
                                ('manga', (.3,0,1.15), .6, 20, 10)]:
    fl.render(P+'_'+nome, alvo, d, yaw, pit, res=(900, 1000))
