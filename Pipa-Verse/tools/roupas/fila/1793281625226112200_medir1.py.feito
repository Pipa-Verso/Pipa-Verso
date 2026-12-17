import bpy, numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
def bvh(n):
    o = bpy.data.objects[n]; oe = o.evaluated_get(dg); me = oe.to_mesh()
    V = [o.matrix_world @ v.co for v in me.vertices]; F = [tuple(p.vertices) for p in me.polygons]
    t = BVHTree.FromPolygons(V, F); oe.to_mesh_clear(); return t, np.array(V)
corpo, _ = bvh('Corpo_F_6_pele')
man, Vm = bvh('mannequin')
d = np.array([corpo.find_nearest(Vector(p))[3] for p in Vm]); print('manequim x corpo F: mediana %.4f p95 %.4f max %.4f m' % (np.median(d), np.percentile(d,95), d.max()))
for g in ('LT1_guide','LT2_guide','LB1_guide','HAT_guide','Ref_camisa_social_F_0_roupa','Ref_calca_social_F_0_roupa','Ref_bone_F_0_roupa'):
    _, V = bvh(g); d = np.array([corpo.find_nearest(Vector(p))[3] for p in V])
    print(f'{g}: {len(V)} vért, distância ao corpo mediana {np.median(d)*1000:.1f} mm, p10 {np.percentile(d,10)*1000:.1f}, p90 {np.percentile(d,90)*1000:.1f}, min {d.min()*1000:.1f}')
lt1, _ = bvh('LT1_guide'); lb1,_=bvh('LB1_guide')
for g in ('Ref_camisa_social_F_0_roupa','Ref_calca_social_F_0_roupa'):
    _, V = bvh(g)
    for gn, gt in (('LT1', lt1), ('LB1', lb1)):
        r=[gt.find_nearest(Vector(p)) for p in V]
        # sinal: fora da guia = (p - ponto) · normal > 0
        s=np.array([ (Vector(p)-h[0]).dot(h[1]) for p,h in zip(V,r)]); dist=np.array([h[3] for h in r])
        perto = dist<0.05
        print(f'  {g} x {gn}: perto {perto.sum()} vért; fora {np.mean(s[perto]>0)*100:.0f}%, folga mediana {np.median(s[perto])*1000:.1f} mm')
