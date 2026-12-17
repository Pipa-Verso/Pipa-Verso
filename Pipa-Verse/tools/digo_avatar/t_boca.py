import numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
co = np.load(D+"cores_vertice.npz")['co']; c = np.load(D+"cores_vertice.npz")['srgb']
x,y,z = co.T
s = (np.abs(x)<0.003)&(z>1.28)&(z<1.47)&(y<-0.1)
zz = np.arange(1.28,1.47,0.002)
for z0 in zz:
    m = s&(np.abs(z-z0)<0.001)
    if m.sum(): 
        i = np.where(m)[0][y[m].argmin()]
        print(round(z0,3), round(y[i],4), c[i].round(2))
