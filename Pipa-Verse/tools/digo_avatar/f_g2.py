import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
col = bpy.data.collections['Genies_base']
for o in col.objects:
    if o.type=='MESH':
        for p in o.data.polygons: p.use_smooth = True
        if o.data.shape_keys: print(o.name, 'sk vals', max(k.value for k in o.data.shape_keys.key_blocks), o.active_shape_key_index, o.show_only_shape_key)
vis = {}
for o in col.objects: vis[o.name]=o.hide_get()
for o in col.objects:
    if o.type=='MESH': o.hide_set(o.name!='G_rosto')
fl.render('g_rosto_so', (1.2, 0.0, 1.32), 0.75, 0, 0, modo='SOLID', lente=80, res=(800,800))
for o in col.objects:
    if o.type=='MESH': o.hide_set(o.name not in ('G_dentes','G_gengiva','G_lingua','G_olhoD','G_olhoE'))
fl.render('g_boca_so', (1.2, 0.0, 1.32), 0.75, 30, 0, modo='SOLID', lente=80, res=(800,800))
for o in col.objects: o.hide_set(vis[o.name])
