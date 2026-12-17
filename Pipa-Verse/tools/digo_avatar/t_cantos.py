import numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
d = np.load(D+"cores_vertice.npz"); co=d['co']; c=d['srgb']; x,y,z=co.T
s = (z>1.325)&(z<1.37)&(y<-0.12)&(c[:,1]<0.66)&(np.abs(x)<0.08)
print('seam n', s.sum(), 'x', x[s].min(), x[s].max())
for xb in np.arange(-0.07,0.071,0.01):
    m = s&(np.abs(x-xb)<0.005)
    if m.sum(): print(round(xb,3), 'z', z[m].mean().round(4), 'y', y[m].mean().round(4), m.sum())
