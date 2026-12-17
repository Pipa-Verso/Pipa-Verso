import bpy, bmesh, math
o = bpy.data.objects['A2_Short_roxo']; bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
for e in bm.edges:
    c = (e.verts[0].co + e.verts[1].co) / 2
    if abs(c.x) < 0.07 and 0.60 < c.z < 0.75 and len(e.link_faces) == 2:
        a = math.degrees(e.link_faces[0].normal.angle(e.link_faces[1].normal))
        if a > 25 or not e.smooth: print(tuple(round(x, 3) for x in c), round(a), 'smooth', e.smooth, 'len', round(e.calc_length(), 4))
    if abs(c.x) < 0.07 and 0.60 < c.z < 0.75 and len(e.link_faces) != 2: print('borda/nm', tuple(round(x, 3) for x in c), len(e.link_faces))
