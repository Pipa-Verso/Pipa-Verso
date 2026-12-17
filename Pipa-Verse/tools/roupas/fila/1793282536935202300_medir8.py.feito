import bpy, numpy as np
for n in ('HAT_guide','Ref_bone_F_0_roupa'):
    o = bpy.data.objects[n]; co = np.array([o.matrix_world @ v.co for v in o.data.vertices])
    print(n, co.min(0).round(3), co.max(0).round(3))
o = bpy.data.objects['HAT_guide']; me=o.data
import bmesh
bm=bmesh.new(); bm.from_mesh(me)
ilhas=[]; vis=set()
for f in bm.faces:
    if f.index in vis: continue
    st=[f]; comp=[]; vis.add(f.index)
    while st:
        g=st.pop(); comp.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h.index not in vis: vis.add(h.index); st.append(h)
    P=np.array([o.matrix_world @ v.co for g in comp for v in g.verts])
    print('ilha', len(comp), P.min(0).round(3), P.max(0).round(3))
# cabeça do corpo
o=bpy.data.objects['Corpo_F_3_pele']; co=np.array([o.matrix_world @ v.co for v in o.data.vertices]); print('cabeça', co.min(0).round(3), co.max(0).round(3))
