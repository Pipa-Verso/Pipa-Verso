import bpy, numpy as np
def pts(n):
    me=bpy.data.objects[n].data; a=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',a); return a.reshape(-1,3)
r = pts('D_rosto'); print('D_rosto min', r.min(0).round(3), 'max', r.max(0).round(3))
o = bpy.data.objects['D_rosto']; print([ (g.name) for g in o.vertex_groups])
nomes=[g.name for g in o.vertex_groups]; W=np.zeros((len(o.data.vertices),len(nomes)))
for v in o.data.vertices:
    for g in v.groups: W[v.index,g.group]=g.weight
print('soma pesos por osso', dict(zip(nomes, W.sum(0).round(1))))
print('sk', o.data.shape_keys and [k.value for k in o.data.shape_keys.key_blocks][:5])
c = pts('D_corpo'); print('D_corpo', c.min(0).round(3), c.max(0).round(3))
