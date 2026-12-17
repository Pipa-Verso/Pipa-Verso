import numpy as np
d = np.load(r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/cores_vertice.npz")
co, c = d['co'], d['srgb']
x,y,z = co.T
V = c.max(1); S = (c.max(1)-c.min(1))/np.maximum(c.max(1),1e-4)
def st(nome, s):
    print(nome, s.sum(), 'V pct', np.percentile(V[s],[5,25,50,75,95]).round(2), 'S', np.percentile(S[s],[5,25,50,75,95]).round(2), 'rgb', c[s].mean(0).round(2))
st('topo careca (z>1.58)', z>1.58)
st('nuca (y>0.08, z 1.38-1.5)', (y>0.08)&(z>1.38)&(z<1.5))
st('lados (|x|>0.13,z1.4-1.52)', (np.abs(x)>0.13)&(z>1.4)&(z<1.52))
st('bochecha', (y<-0.1)&(z>1.33)&(z<1.4)&(np.abs(x)>0.05)&(np.abs(x)<0.09))
st('braço', (np.abs(x)>0.45)&(np.abs(x)<0.6)&(z>1.1))
print('y range head', y[z>1.35].min(), y[z>1.35].max(), 'x', x[z>1.35].min(), x[z>1.35].max())
