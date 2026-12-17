import bpy, numpy as np
for o in bpy.data.collections['Corpo_F'].objects:
    if o.type == 'MESH':
        P = np.array([v.co[:] for v in o.data.vertices]); print(o.name, o.get('papel'), len(P), 'zmin', P[:, 2].min().round(3) if len(P) else '-', [m.name for m in o.modifiers], o.data.attributes.keys()[:8])
t = bpy.data.objects['Tenis_Digo']; P = np.array([v.co[:] for v in t.data.vertices]); print('tenis zmax', P[:, 2].max(), 'boca', np.percentile(P[:, 2], 99))
