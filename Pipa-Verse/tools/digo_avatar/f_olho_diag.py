import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
bpy.data.objects['Digo_novo_malha'].hide_set(True)
col = bpy.data.collections['Digo_avatar']
def expr(d):
    for o in col.objects:
        if o.type=='MESH' and o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]: k.value = d.get(k.name, 0.0)
expr({'EYES_CLOSED_L':1,'EYES_CLOSED_R':1})
for o in col.objects: o.color = (0.3,0.6,1,1) if o.name.startswith('D_olho') else (0.9,0.7,0.6,1)
w,a = fl.area3d(); sp = a.spaces.active
sp.shading.color_type = 'OBJECT'
fl.render('od_solido', (0.05, -.12, 1.43), .12, 10, 0, modo='SOLID', lente=50, res=(800, 600))
bpy.data.objects['D_olhoE'].hide_set(True)
fl.render('od_sem_globo', (0.05, -.12, 1.43), .16, 10, 0, lente=50, res=(800, 600))
bpy.data.objects['D_olhoE'].hide_set(False)
sp.shading.color_type = 'MATERIAL'
expr({})
