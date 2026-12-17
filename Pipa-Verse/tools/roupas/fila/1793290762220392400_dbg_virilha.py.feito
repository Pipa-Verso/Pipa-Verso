import bpy, numpy as np
for n in ('Calca_gari', 'Calca_policial', 'Ref_calca_social_F_0_roupa'):
    me = bpy.data.objects[n].data
    pon = [f for f in me.polygons if min(me.vertices[i].co.x for i in f.vertices) < -0.004 and max(me.vertices[i].co.x for i in f.vertices) > 0.004]
    zs = sorted(f.center.z for f in pon)
    cen = [f for f in me.polygons if abs(f.center.x) < 0.015]
    print('VIR', n, 'faces cruzando x=0:', len(pon), 'z min', round(zs[0], 3) if zs else None, '| faces perto do meio z min', round(min(f.center.z for f in cen), 3) if cen else None)
c = bpy.data.objects['Corpo_F_6_pele'].data
cen = [v.co.z for v in c.vertices if abs(v.co.x) < 0.006 and v.co.z < 0.9]
print('VIR corpo virilha z', round(min(cen), 3))
