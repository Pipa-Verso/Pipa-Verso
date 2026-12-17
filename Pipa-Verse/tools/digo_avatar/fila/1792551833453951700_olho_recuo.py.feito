import bpy, numpy as np, sys
RECUO = 0.002
for n in ['D_olhoE', 'D_olhoD']:
    me = bpy.data.objects[n].data
    for kb in me.shape_keys.key_blocks:
        a = np.empty(len(me.vertices) * 3, np.float32); kb.data.foreach_get('co', a); a = a.reshape(-1, 3); a[:, 1] += RECUO
        kb.data.foreach_set('co', a.ravel())
    me.update()
print('olhos recuados', RECUO)
