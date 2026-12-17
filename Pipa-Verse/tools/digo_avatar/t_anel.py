import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
z = np.load(D+"ajuste_fino.npz"); inv, nv = z['inv'], z['nv']; GOn = z['GOn']
me = bpy.data.objects['D_rosto'].data; idx = inv[nv[0]:]
B = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
import json
lacos = json.load(open(D+"g_rosto_lacos.json"))
G = np.array([v.co for v in bpy.data.objects['G_rosto'].data.vertices])
for s in (1,-1):
    l = [l for l in lacos if len(l)==18 and np.sign(G[l,0].mean())==s][0]
    # ordem do laço
    c = B[l].mean(0); ang = np.arctan2(B[l,2]-c[2], s*(B[l,0]-c[0])); o = np.argsort(ang)
    cg = G[l].mean(0); 
    print('olho', s)
    for i in np.array(l)[o]:
        p = B[i]-c; g = G[i]-cg
        print(f'  D x{s*p[0]*1000:6.1f} z{p[2]*1000:6.1f} y{p[1]*1000:6.1f}   G x{s*g[0]*1000:6.1f} z{g[2]*1000:6.1f}')
