import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.ver('a1_v_lado', ['A1_Calca'], 'lado', perto=((0.0, -0.02, 0.68), 0.35))
foto.ver('a1_v_34', ['A1_Calca'], '34', perto=((0.0, -0.02, 0.68), 0.35))
import numpy as np
o = bpy.data.objects['A1_Calca']
P = np.array([v.co[:] for v in o.data.vertices])
for z in (0.62, 0.65, 0.68, 0.71, 0.74, 0.77):
    s = P[(abs(P[:,2]-z)<0.006) & (P[:,1]<0.03)]
    if len(s)==0: continue
    meio = s[abs(s[:,0])<0.012][:,1].min() if (abs(s[:,0])<0.012).any() else None
    cx = s[abs(abs(s[:,0])-0.05)<0.008][:,1].min()
    print(z, 'meio', meio and round(meio,4), 'coxa', round(cx,4))
