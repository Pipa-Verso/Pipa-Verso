import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
bpy.data.objects['Digo_novo_malha'].hide_set(True)
col = bpy.data.collections['Digo_avatar']
def expr(d):
    for o in col.objects:
        if o.type=='MESH' and o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]: k.value = d.get(k.name, 0.0)
P = 'olho15'
for nome, d in [('aberto', {}), ('fechado', {'EYES_CLOSED_L':1,'EYES_CLOSED_R':1})]:
    expr(d); fl.render(P+'_'+nome, (0.05, -.12, 1.43), .16, 10, 0, lente=50, res=(800, 600))
expr({})
