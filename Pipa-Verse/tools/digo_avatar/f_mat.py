import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
P = 'mat3'
bpy.data.objects['Digo_novo_malha'].hide_set(True)
col = bpy.data.collections['Digo_avatar']
def expr(d):
    for o in col.objects:
        if o.type=='MESH' and o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]: k.value = d.get(k.name, 0.0)
expr({})
fl.render(P+'_rosto', (0, -.08, 1.42), .42, 0, 0, lente=50, res=(900, 900))
fl.render(P+'_rosto34', (0, -.08, 1.42), .42, 35, 5, lente=50, res=(900, 900))
fl.render(P+'_corpo', (0, 0, .82), 2.6, 0, 0, res=(900, 1100))
expr({'EYES_LOOK_LEFT_L':1,'EYES_LOOK_LEFT_R':1,'LIP_CORNER_PULLER_L':.8,'LIP_CORNER_PULLER_R':.8,'CHEEK_RAISER_L':.5,'CHEEK_RAISER_R':.5})
fl.render(P+'_sorri_olha', (0, -.08, 1.42), .42, 0, 0, lente=50, res=(900, 900))
expr({})
