import bpy, bmesh, numpy as np, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa
o = bpy.data.objects['Camisa_gari']; bm = bmesh.new(); bm.from_mesh(o.data)
lay = bm.faces.layers.int.get('peca')
base = [f for f in bm.faces if f[lay] == 0]
bord = [e for e in bm.edges if len([f for f in e.link_faces if f[lay] in (0, 10)]) == 1 and all(v.co.x > 0.2 for v in e.verts)]
S, ax, L = camisa.eixo_braco(1)
vs = set(v for e in bord for v in e.verts)
print('arestas de borda na manga +x:', len(bord), 'vértices', len(vs))
for v in sorted(vs, key=lambda v: (np.array(v.co) - S) @ ax)[-6:]:
    print('  s', round((np.array(v.co) - S) @ ax, 4), 'faces', len(v.link_faces), [f[lay] for f in v.link_faces], tuple(round(c, 3) for c in v.co))
# vértices com faces de peça 10 que estão além da borda
