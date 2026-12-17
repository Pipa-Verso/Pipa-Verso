exec(open(r'a23_s1.py',encoding='utf-8').read())
NOME='A2_Short_roxo'
import bpy, bmesh, math
o = bpy.data.objects[NOME]; bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
dob = [((e.verts[0].co + e.verts[1].co) / 2) for e in bm.edges if len(e.link_faces) == 2 and e.smooth and math.degrees(e.link_faces[0].normal.angle(e.link_faces[1].normal)) > 60]
print(NOME, 'dobras >60°:', len(dob), [tuple(round(x, 3) for x in c) for c in dob[:12]])
