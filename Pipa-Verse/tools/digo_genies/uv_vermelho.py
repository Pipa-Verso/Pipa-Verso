# faces vermelhas no cabelo (fora dos lábios): o UV delas passa a apontar para um ponto escuro do cabelo (a textura não muda)
import bpy, bmesh, numpy as np
ob = bpy.data.objects['Digo_cabeca']; me = ob.data
img = bpy.data.images['digo_cabeca_cor']; W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
bm = bmesh.new(); bm.from_mesh(me); uvl = bm.loops.layers.uv.active
def cor(uv): return px[min(H - 1, int(uv[1] * H)), min(W - 1, int(uv[0] * W)), :3]
escuro_uv = None; troca = []
for f in bm.faces:
    if f.material_index != 0: continue
    c = f.calc_center_median()
    cs = np.array([cor(l[uvl].uv) for l in f.loops]); m = cs.mean(0)
    if escuro_uv is None and c.z > 1.33 and c.y > 0.03 and m.mean() < 0.12: escuro_uv = f.loops[0][uvl].uv.copy()
    labio = c.z < 1.30 and abs(c.x) < 0.045 and c.y < -0.09
    if labio or c.z < 1.26 or not (m[0] > m[1] * 2.0 and m[0] > 0.10): continue
    # só no meio do cabelo: a maioria das faces vizinhas é escura
    viz = {g for e in f.edges for g in e.link_faces if g is not f}
    esc = [np.array([cor(l[uvl].uv) for l in g.loops]).mean() < 0.15 for g in viz]
    if esc and sum(esc) >= 0.6 * len(esc): troca.append(f)
for f in troca:
    for l in f.loops: l[uvl].uv = escuro_uv
bm.to_mesh(me); bm.free(); me.update()
print('faces vermelhas no cabelo trocadas:', len(troca))
