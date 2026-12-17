import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
col = bpy.data.collections['Digo_avatar']
bpy.data.objects['Digo_novo_malha'].hide_set(True)
def expr(d):
    for o in col.objects:
        if o.type=='MESH' and o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]: k.value = d.get(k.name, 0.0)
cores = {'D_olhoD':(1,1,1,1),'D_olhoE':(1,1,1,1),'D_dentes':(1,1,.9,1),'D_gengiva':(.9,.4,.4,1),'D_lingua':(.8,.3,.3,1),'D_cilios':(.1,.1,.1,1),'D_sobrancelha':(.1,.1,.1,1)}
for o in col.objects: o.color = cores.get(o.name,(0.3,0.6,1.0,1))
P = 'ex5'
for nome, d in [('neutro',{}), ('olhos_fechados',{'EYES_CLOSED_L':1,'EYES_CLOSED_R':1}), ('boca_aberta',{'JAW_DROP':1}),
                ('sorriso',{'LIP_CORNER_PULLER_L':.85,'LIP_CORNER_PULLER_R':.85,'CHEEK_RAISER_L':.5,'CHEEK_RAISER_R':.5,'UPPER_LIP_RAISER_L':.3,'UPPER_LIP_RAISER_R':.3,'JAW_DROP':.1}),
                ('olhar_esq',{'EYES_LOOK_LEFT_L':1,'EYES_LOOK_LEFT_R':1}), ('bravo',{'BROW_LOWERER_L':1,'BROW_LOWERER_R':1,'LID_TIGHTENER_L':.4,'LID_TIGHTENER_R':.4,'LIP_PRESSOR_L':.5,'LIP_PRESSOR_R':.5})]:
    expr(d)
    fl.render(P+'_'+nome, (0, -.08, 1.42), .42, 0, 0, modo='SOLID', lente=50, res=(800, 800))
expr({})
fl.render(P+'_neutro_34', (0, -.08, 1.42), .42, 35, 5, modo='SOLID', lente=50, res=(800, 800))
