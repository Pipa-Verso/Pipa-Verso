import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
for o in bpy.data.collections['Genies_base'].objects: o.hide_set(True)
dm = bpy.data.objects['Digo_novo_malha']
for o in bpy.data.collections['Digo_avatar'].objects:
    o.hide_set(False); o.color = (0.3, 0.6, 1.0, 1)
    for p in o.data.polygons: p.use_smooth = True
w,a = fl.area3d(); sp=a.spaces.active
sp.shading.type='SOLID'; sp.shading.color_type='OBJECT'
dm.color = (1, 0.7, 0.5, 1)
pre = 'fi'
dm.hide_set(False)
fl.render(pre+'_frente_sob', (0, 0, .82), 2.6, 0, 0, modo='SOLID', res=(900, 1100))
fl.render(pre+'_lado_sob', (0, 0, .82), 2.6, 90, 0, modo='SOLID', res=(900, 1100))
dm.hide_set(True)
fl.render(pre+'_frente_so', (0, 0, .82), 2.6, 0, 0, modo='SOLID', res=(900, 1100))
fl.render(pre+'_rosto_so', (0, -.05, 1.42), .6, 0, 0, modo='SOLID', res=(900, 900))
fl.render(pre+'_rosto_lado', (0, -.05, 1.42), .6, 70, 0, modo='SOLID', res=(900, 900))
dm.hide_set(False)
dm.hide_set(True)
fl.render(pre+'_tras_so', (0, 0, .82), 2.6, 180, 0, modo='SOLID', res=(900, 1100))
fl.render(pre+'_lado_so', (0, 0, .82), 2.6, 90, 0, modo='SOLID', res=(900, 1100))
fl.render(pre+'_mao', (0.75, 0, 1.17), .45, 0, 60, modo='SOLID', res=(900, 900))
fl.render(pre+'_pe', (0.18, -0.05, 0.08), .5, 30, 15, modo='SOLID', res=(900, 900))
dm.hide_set(False)
