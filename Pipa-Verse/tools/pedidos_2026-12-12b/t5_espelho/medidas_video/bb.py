from PIL import Image; import numpy as np
bg=np.array([251,235,179])
for i in range(1,1069):
    im=np.asarray(Image.open('fr/%04d.png'%i).convert('RGB'))[:, 20:980].astype(int)
    m=np.abs(im-bg).sum(2)>40
    ys,xs=np.nonzero(m)
    # head width at row top+40
    top=ys.min(); bot=ys.max()
    r=np.nonzero(m[top+60])[0]
    # eye: darkest purple pixels region in head
    print(i,top,bot,xs.min(),xs.max(),r.min() if len(r) else -1,r.max() if len(r) else -1)
