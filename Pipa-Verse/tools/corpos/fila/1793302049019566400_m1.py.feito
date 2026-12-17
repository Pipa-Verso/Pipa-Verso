import bpy, numpy as np
def P(n): o=bpy.data.objects[n]; return np.array([v.co[:] for v in o.data.vertices])
for suf in ['Menino_antes','Menina_antes']:
    B=np.vstack([P(suf+'_6_pele'),P(suf+'_7_roupa'),P(suf+'_8_roupa')]); H=P(suf+'_3_pele'); T=P(suf+'_8_roupa')
    print(suf,'corpo min',B.min(0).round(3),'max',B.max(0).round(3)); print(' cabeça',H.min(0).round(3),H.max(0).round(3))
    for z in np.arange(0.62,1.22,0.04):
        s=B[(abs(B[:,2]-z)<0.012)&(abs(B[:,0])<0.2)]
        if not len(s): continue
        c=s[abs(s[:,0])<0.03]; c2=s[abs(abs(s[:,0])-0.055)<0.02]
        print(f"  z{z:.2f} larg {s[:,0].max()-s[:,0].min():.3f} frente(x0) {c[:,1].min() if len(c) else 0:.3f} frente(x55) {c2[:,1].min() if len(c2) else 0:.3f} costas {s[:,1].max():.3f}")
    for z in np.arange(1.20,1.46,0.02):
        s=H[abs(H[:,2]-z)<0.008]
        if len(s): print(f"  cab z{z:.2f} larg {s[:,0].max()-s[:,0].min():.3f} frente {s[:,1].min():.3f} tras {s[:,1].max():.3f}")
    print(' camiseta', T.min(0).round(3), T.max(0).round(3))
