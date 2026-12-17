# faces do logo do N1: dobra entre elas (final x catálogo)
import bpy, numpy as np, conjuntos as CJ
o = bpy.data.objects['Bone_N1_Digo_M']; me = o.data
U = np.zeros(len(me.loops)*2); me.uv_layers['map1'].data.foreach_get('uv', U); U = U.reshape(-1,2)
dg = bpy.context.evaluated_depsgraph_get(); oe = o.evaluated_get(dg); m2 = oe.to_mesh(); F = np.array([v.co[:] for v in m2.vertices]); oe.to_mesh_clear()
with bpy.data.libraries.load(CJ.ARQ) as (a_, b_): b_.objects = ['Bone_N1_Digo_M']
src = b_.objects[0]; A = np.array([v.co[:] for v in src.data.vertices]); bpy.data.objects.remove(src)
fs = []
for p in me.polygons:
    uv = U[list(p.loop_indices)]
    if ((uv[:,0]>0.84)&(uv[:,0]<0.93)&(uv[:,1]>0.24)&(uv[:,1]<0.38)).any(): fs.append(p)
def n(P, p):
    v = [P[i] for i in p.vertices]; c = np.cross(v[1]-v[0], v[2]-v[0]); return c/np.linalg.norm(c)
for p in fs:
    print(p.index, list(p.vertices), 'uv', np.round(U[list(p.loop_indices)],3).tolist())
for i,p in enumerate(fs):
    for q in fs[i+1:]:
        if set(p.vertices)&set(q.vertices):
            a = np.degrees(np.arccos(np.clip(n(A,p)@n(A,q),-1,1))); f = np.degrees(np.arccos(np.clip(n(F,p)@n(F,q),-1,1)))
            print(' dobra', p.index, q.index, 'catálogo', round(a,1), 'final', round(f,1))
