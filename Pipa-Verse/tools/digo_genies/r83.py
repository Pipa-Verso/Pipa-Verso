# onde fica o logo do N1 em relação à aba (para a costura não pegar nele)
import bpy, numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
o = bpy.data.objects['Bone_N1_Digo_M']; me = o.data
U = np.zeros(len(me.loops)*2); me.uv_layers['map1'].data.foreach_get('uv', U); U = U.reshape(-1,2)
LV = np.array([l.vertex_index for l in me.loops])
logo = np.unique(LV[(U[:,0]>0.855)&(U[:,0]<0.915)&(U[:,1]>0.26)&(U[:,1]<0.36)])
vals = np.array([x.value for x in me.attributes['peca'].data]); aba = set()
for p in me.polygons:
    if vals[p.index]==13: aba.update(p.vertices)
P = np.array([v.co[:] for v in me.vertices]); ia = np.array(sorted(aba))
kd = KDTree(len(ia))
for n,i in enumerate(ia): kd.insert(Vector(P[i]), n)
kd.balance()
d = [kd.find(Vector(P[i]))[2] for i in logo]
print('logo verts', len(logo), 'dist aba mm min/max', round(min(d)*1000,1), round(max(d)*1000,1))
# faces que tocam o logo: arestas de UV costuradas (vértice com mais de uma UV)?
for i in logo[:40]:
    uvs = np.unique(np.round(U[LV==i],4),axis=0)
    if len(uvs)>1: print(' costura UV no vert', i, uvs.tolist(), 'dist', round(kd.find(Vector(P[i]))[2]*1000,1))
