import numpy as np, sys
def ler(f):
    b=open(f,'rb').read(); nv=np.frombuffer(b,np.int32,1,0)[0]
    v=np.frombuffer(b,np.float32,nv*3,4).reshape(-1,3); o=4+nv*12
    ni=np.frombuffer(b,np.int32,1,o)[0]; t=np.frombuffer(b,np.int32,ni,o+4).reshape(-1,3)
    return v.astype(np.float64),t
if __name__=='__main__':
    for f in sys.argv[1:]:
        v,t=ler(f); a=v[t]; n=np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]); ar=np.linalg.norm(n,axis=1)/2
        nn=n/np.maximum(ar[:,None]*2,1e-12)
        print(f, 'v',len(v),'t',len(t),'min',v.min(0).round(2),'max',v.max(0).round(2))
        print(' area',ar.sum().round(1),'area up(ny>0.95)',ar[nn[:,1]>0.95].sum().round(1),'down',ar[nn[:,1]<-0.95].sum().round(1),'vert(|ny|<0.3)',ar[np.abs(nn[:,1])<0.3].sum().round(1))
        print(' y hist', np.histogram(a[:,:,1].mean(1),bins=10))
        print(' tri area pct', np.percentile(ar,[5,50,95]).round(4))
