import bpy, bmesh
src = bpy.data.objects['A1_Ref_joggers_0_roupa']
bm = bmesh.new(); bm.from_mesh(src.data); bm.verts.ensure_lookup_table()
vis = set(); ilhas = []
for v in bm.verts:
    if v in vis: continue
    pilha = [v]; ilha = []; vis.add(v)
    while pilha:
        a = pilha.pop(); ilha.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b not in vis: vis.add(b); pilha.append(b)
    ilhas.append(ilha)
ilhas.sort(key=len, reverse=True)
for il in ilhas:
    zs = [ (src.matrix_world @ v.co).z for v in il]; xs = [(src.matrix_world @ v.co).x for v in il]
    print(len(il), 'z', round(min(zs),3), round(max(zs),3), 'x', round(min(xs),3), round(max(xs),3))
import numpy as np
for il in ilhas[:2]:
    P = np.array([ (src.matrix_world @ v.co)[:] for v in il if 0.3 < (src.matrix_world @ v.co).z < 0.5])
    lado = np.sign(P[:,0]); r = np.hypot(P[:,0]-lado*0.061, P[:,1]-0.03)
    print('raio medio perna', len(il), round(r.mean(),4))
apagar = [v for il in ilhas if len(il) < 200 for v in il]
bmesh.ops.delete(bm, geom=apagar, context='VERTS')
me = bpy.data.meshes.new('A1_Ref_joggers_limpa'); bm.to_mesh(me); bm.free()
o = bpy.data.objects.get('A1_Ref_joggers_limpa')
if o: bpy.data.objects.remove(o)
o = bpy.data.objects.new('A1_Ref_joggers_limpa', me); o.matrix_world = src.matrix_world
bpy.data.collections['A1_Ref_joggers'].objects.link(o); o.hide_render = True
print('ok', len(me.vertices))
