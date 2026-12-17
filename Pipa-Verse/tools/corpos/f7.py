import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/corpos")
import formas, foto; importlib.reload(formas); importlib.reload(foto)
formas.aplicar()
for o in bpy.data.objects:
    if o.type == 'MESH': o.data.shade_smooth()
# rosto da menina nova x menina de hoje: deslocamento por parte acima do pescoço (z > 1.21)
for p in ['3_pele','0_boca','1_boca','2_boca','4_olhoD','5_olhoE','9_sobrancelha','10_cilios']:
    o = bpy.data.objects['Menina_nova_' + p]; k = o.data.shape_keys.key_blocks
    B = np.array([v.co[:] for v in k['Base'].data]); F = np.array([v.co[:] for v in k['Forma'].data])
    d = np.linalg.norm(F - B, axis=1); m = B[:, 2] > 1.21
    print(p, 'rosto(z>1,21) max mm', round(float(d[m].max()) * 1000, 3) if m.any() else '-', '| tudo max mm', round(float(d.max()) * 1000, 2))
m = formas.medir()
print('menino', {p: (v['esticar_max'], v['encolher_min'], v['zmin_mm']) for p, v in m['Menino_novo'].items() if p in ('3_pele','6_pele')})
print('menina', {p: (v['esticar_max'], v['encolher_min'], v['zmin_mm']) for p, v in m['Menina_nova'].items() if p in ('3_pele','6_pele')})
for t in ['Menina_nova', 'Menina_antes']:
    x = bpy.data.objects['Esq_' + t].location.x
    foto.ver('f7_rosto_' + t, [t, 'Esqueleto_Esq_' + t], 'frente', perto=((x, 0, 1.33), 0.6))
    foto.ver('f7_rosto34_' + t, [t, 'Esqueleto_Esq_' + t], '34', perto=((x, 0, 1.30), 0.7))
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = False
for o in bpy.data.objects:
    if o.type in ('CAMERA', 'LIGHT'): o.hide_set(True)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.overlay.show_overlays = True; r3 = sp.region_3d; r3.view_perspective = 'PERSP'
            r3.view_location = (0, 0, 0.8); r3.view_rotation = (0.7071, 0.7071, 0, 0); r3.view_distance = 4.2
bpy.ops.wm.save_mainfile()
