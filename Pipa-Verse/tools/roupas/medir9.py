# gabarito: perímetro (corte horizontal) do tronco e da manga da camisa de referência Genies x a nossa x o corpo
import bpy, bmesh, numpy as np
from mathutils import Vector
def corte(nome, z, xmax=0.2):
    o = bpy.data.objects[nome]; bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=(0,0,z), plane_no=(0,0,1))
    pts = np.array([v.co[:2] for v in r['geom_cut'] if isinstance(v, bmesh.types.BMVert) and abs(v.co.x) < xmax])
    bm.free()
    if len(pts) < 3: return None
    c = pts.mean(0); a = np.arctan2(pts[:,1]-c[1], pts[:,0]-c[0]); o_ = np.argsort(a)
    # perímetro da envoltória externa por ângulo (64 setores)
    rr = np.zeros(64)
    for p, ang in zip(pts, a):
        k = int((ang+np.pi)/(2*np.pi)*64) % 64; rr[k] = max(rr[k], np.linalg.norm(p-c))
    rr[rr==0] = np.median(rr[rr>0])
    th = np.linspace(-np.pi, np.pi, 65)[:-1]
    P = np.c_[np.cos(th)*rr, np.sin(th)*rr]
    per = np.linalg.norm(np.diff(np.r_[P, P[:1]], axis=0), axis=1).sum()
    return round(per*100, 1), round((pts[:,0].max()-pts[:,0].min())*100, 1), round((pts[:,1].max()-pts[:,1].min())*100, 1)
print('z | corpo | ref Genies | nossa  (perímetro cm, largura cm, profundidade cm)')
for z in (1.05, 1.00, 0.95, 0.90, 0.85, 0.80, 0.75, 0.70, 0.66):
    print(z, corte('Corpo_F_6_pele', z, 0.19), corte('Ref_camisa_social_F_0_roupa', z, 0.19), corte('Camisa_policial', z, 0.19) if False else corte('Camisa_policial', z, 1.5))
r = bpy.data.objects['Ref_camisa_social_F_0_roupa']; co = np.array([r.matrix_world @ v.co for v in r.data.vertices])
print('ref: barra z', co[:,2].min().round(3), ' manga até x', co[:,0].max().round(3))
