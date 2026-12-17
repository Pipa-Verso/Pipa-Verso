import bpy, bmesh, numpy as np
def lw(nome, z, dx=0.0):
    o = bpy.data.objects[nome]; bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=(0,0,z), plane_no=(0,0,1))
    P = np.array([v.co[:2] for v in r['geom_cut'] if isinstance(v, bmesh.types.BMVert)]); bm.free()
    P = P[np.abs(P[:,0]-dx) < 0.19]
    return (round((P[:,0].max()-P[:,0].min())*100,1), round((P[:,1].max()-P[:,1].min())*100,1)) if len(P) else None
print('z | ref Genies (larg, prof cm) | policial')
for z in (1.00, 0.95, 0.90, 0.85, 0.80, 0.75, 0.70):
    print(z, lw('Ref_camisa_social_F_0_roupa', z), lw('Camisa_policial', z, 1.2))
