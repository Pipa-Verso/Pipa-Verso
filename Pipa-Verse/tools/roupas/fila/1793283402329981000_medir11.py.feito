import bpy, bmesh, numpy as np
def perna(nome, z, dx=0.0):
    o = bpy.data.objects[nome]; bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=(0,0,z), plane_no=(0,0,1))
    P = np.array([v.co[:2] for v in r['geom_cut'] if isinstance(v, bmesh.types.BMVert)]); bm.free()
    P = P[(P[:,0]-dx > 0.0) & (P[:,0]-dx < 0.2)]
    return (round((P[:,0].max()-P[:,0].min())*100,1), round((P[:,1].max()-P[:,1].min())*100,1)) if len(P) else None
print('z | corpo perna | ref calça | gari | policial  (larg, prof cm, perna esquerda)')
for z in (0.80, 0.70, 0.60, 0.50, 0.40, 0.30, 0.20, 0.15):
    print(z, perna('Corpo_F_6_pele', z), perna('Ref_calca_social_F_0_roupa', z), perna('Calca_gari', z), perna('Calca_policial', z, 1.2))
