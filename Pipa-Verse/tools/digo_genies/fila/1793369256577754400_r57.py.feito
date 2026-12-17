import bpy, numpy as np
print(bpy.data.filepath)
for n in ('Camiseta_Digo', 'Bermuda_Digo', 'Meia_Digo', 'Tenis_Digo'):
    f = bpy.data.objects[n].data; m = bpy.data.objects[n + '_M'].data
    ok = len(f.loops) == len(m.loops) and all(a.vertex_index == b.vertex_index for a, b in zip(f.loops, m.loops))
    if not ok: print(n, 'TOPOLOGIA DIFERENTE', len(f.loops), len(m.loops)); continue
    U = np.zeros(len(f.loops) * 2); f.uv_layers['map1'].data.foreach_get('uv', U)
    m.uv_layers['map1'].data.foreach_set('uv', U); m.update(); print(n, 'UV copiado para', n + '_M')
bpy.ops.wm.save_mainfile()
