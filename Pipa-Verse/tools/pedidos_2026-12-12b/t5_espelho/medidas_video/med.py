from PIL import Image; import numpy as np, sys
rows=(438,554,670,786); out=[]
prev=None
for i in range(1,1069):
    im=np.asarray(Image.open('fr/%04d.png'%i).convert('RGB')).astype(int)
    hs=[]
    for y in rows:
        r=im[y,1500:1930]; sat=r.max(1)-r.min(1)
        nc=np.where(sat<40)[0]
        # longest run
        best=(0,0);s=None
        for k in range(len(nc)):
            if s is None or nc[k]!=nc[k-1]+1: s=nc[k]
            if nc[k]-s>best[1]-best[0]: best=(s,nc[k])
        hs.append((best[0]+best[1])/2+1500 if best[1]-best[0]>15 else -1)
    head=im[240:440,380:640].astype(float)
    d=np.abs(head-prev).mean() if prev is not None else 0; prev=head
    # head centroid of non-bg (bg sat high yellow)
    hh=im[240:440,380:640]; m=(hh.max(2)-hh.min(2))<60
    ys,xs=np.nonzero(m); cx=xs.mean() if len(xs) else -1
    out.append((i,*hs,d,cx))
    print(i,' '.join('%6.1f'%h for h in hs),'%5.2f'%d,'%6.2f'%cx)
