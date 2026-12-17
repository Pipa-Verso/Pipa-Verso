import bpy, bmesh, numpy as np, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa
o = bpy.data.objects['Camisa_gari']; bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int.get('peca')
S, ax, L = camisa.eixo_braco(1)
def sr(v):
    p = np.array(v.co); s = (p - S) @ ax; return s, np.linalg.norm(p - (S + ax * s))
# raio máximo da manga (peça 0) perto da boca por ângulo; peças 0/10 com s>0.13
for tag in (0, 10, 2):
    pts = [sr(v) for f in bm.faces if f[lay] == tag for v in f.verts if v.co.x > 0.2]
    pts = [p for p in pts if p[0] > 0.12]
    if pts: a = np.array(pts); print(tag, 's', a[:,0].min().round(3), a[:,0].max().round(3), 'r', a[:,1].min().round(3), a[:,1].max().round(3))
# vértices da peça 0 com s > s_fim+1mm (espetando além da boca)
sf = 0.78 * L
fora = [v for f in bm.faces if f[lay] in (0, 10) for v in f.verts if v.co.x > 0.2 and sr(v)[0] > sf + 0.001]
print('além da boca:', len(set(fora)), [tuple(round(c,3) for c in v.co) for v in list(set(fora))[:5]])
