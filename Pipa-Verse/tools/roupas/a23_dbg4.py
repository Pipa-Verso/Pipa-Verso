import bpy, sys, importlib, math, bmesh; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, bermuda, shorts, ali_23 as A; [importlib.reload(m) for m in (camisa, calca, jeans, bermuda, shorts, A)]
def dobras(bm, tag=''):
    bm.normal_update()
    d = [e for e in bm.edges if len(e.link_faces) == 2 and e.smooth and math.degrees(e.link_faces[0].normal.angle(e.link_faces[1].normal)) > 60]
    print(tag, len(d), [tuple(round(x, 3) for x in (e.verts[0].co + e.verts[1].co) / 2) for e in d[:5]])
P = A.SHORT
bm = calca.base(P); dobras(bm, 'base')
jeans.apertar(bm, folga_coxa=P['folga_coxa'], folga_joelho=0.02, folga_barra=0.06, z_ini=0.72); dobras(bm, 'apertar')
A.soltar_pernas(bm, P); dobras(bm, 'soltar')
bermuda.separar_pernas(bm); dobras(bm, 'separar')
jeans.achatar_virilha(bm); dobras(bm, 'achatar')
shorts.cortar_pernas(bm, P); dobras(bm, 'cortar')
jeans.achatar_virilha(bm); dobras(bm, 'achatar2')
shorts.alisar_faixa(bm, P['z_entre'] - 0.01, P['z_entre'] + 0.05); dobras(bm, 'faixa')
