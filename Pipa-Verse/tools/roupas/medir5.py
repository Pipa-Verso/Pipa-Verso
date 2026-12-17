import bpy, numpy as np
o = bpy.data.objects['LT2_guide']; me=o.data
co=np.array([o.matrix_world @ v.co for v in me.vertices])
S=np.array([0.128,0.067,1.107]); E=np.array([0.307,0.071,1.004]); ax=(E-S)/np.linalg.norm(E-S)
m=co[:,0]>0.10
s=(co[m]-S)@ax
h,b=np.histogram(s,bins=60,range=(-0.05,0.40))
for hh,bb in zip(h,b): print(round(bb,3),hh)
# pescoço: anel e eixo
print('quads', len(me.polygons))
