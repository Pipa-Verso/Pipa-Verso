import bpy, numpy as np
v7 = r"D:/Pipa Verse/Pipa-Verse/Avatar/Digo_Genies_v7_nariz_suave_2026-10-30.blend"
with bpy.data.libraries.load(v7) as (a, b): b.meshes = [bpy.data.objects['Digo_cabeca'].data.name]
m7 = b.meshes[0]; cur = bpy.data.objects['Digo_cabeca'].data
A = np.array([v.co[:] for v in cur.vertices]); B = np.array([v.co[:] for v in m7.vertices])
print('cabeca', len(A), len(B), 'dif max mm', round(float(np.abs(A - B).max()) * 1000, 3) if len(A) == len(B) else '-')
bpy.data.meshes.remove(m7)
print('visiveis', [o.name for o in bpy.context.view_layer.objects if o.visible_get()])
