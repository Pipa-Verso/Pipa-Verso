import pickle,sys,numpy as np
for nome in ('web.pkl','proj.pkl'):
    r=pickle.load(open(nome,'rb')); print('==',nome)
    for c in r['cols']:
        T=c['tri']
        if T is None: continue
        T=T.astype(float); n=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); ln=np.linalg.norm(n,axis=1)+1e-12; ny=n[:,1]/ln
        cy=T[:,:,1].mean(1); cx=T[:,:,0].mean(1); cz=T[:,:,2].mean(1)
        reg=(cx>-45)&(cx<-20)&(cz>45)&(cz<70)&(cy>-0.5)&(cy<0.6)
        up=(reg&(ny>0.5)).sum(); dn=(reg&(ny<-0.5)).sum()
        if up+dn==0: continue
        M=c.get('M'); det=np.linalg.det(M[:3,:3]) if M is not None else 0
        esc=np.linalg.norm(M[:3,:3],axis=0) if M is not None else None
        print('%-16s %-4s L%s %s trig=%s up=%5d dn=%5d det=%+.3f pos=%s esc=%s | %s | %s'%(c['cena'],c['tipo'],c['layer'],'A' if c['ativo'] else 'INAT',c['trig'],up,dn,det,np.round(M[:3,3],2),np.round(esc,3),c['cam'][-70:],c['malha'][-75:]))
