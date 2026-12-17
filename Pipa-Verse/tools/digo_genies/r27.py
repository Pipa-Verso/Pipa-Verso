import bpy, numpy as np
v7 = r"D:/Pipa Verse/Pipa-Verse/Avatar/Digo_Genies_v7_nariz_suave_2026-10-30.blend"
with bpy.data.libraries.load(v7) as (a, b):
    print('objetos v7', a.objects); print('colecoes v7', a.collections)
    b.objects = [n for n in a.objects if n.startswith('Digo_genies_')]
for o in b.objects:
    c = bpy.data.objects.get(o.name.rsplit('.', 1)[0])
    ka = [(k.name, round(k.value, 2)) for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else None
    kc = [(k.name, round(k.value, 2)) for k in c.data.shape_keys.key_blocks] if c.data.shape_keys else None
    A = np.array([v.co[:] for v in o.data.vertices]); C = np.array([v.co[:] for v in c.data.vertices])
    print(c.name, 'oculto v7', o.hide_viewport, o.hide_render, '| agora', c.hide_viewport, c.hide_get(), 'keys iguais', ka == kc, 'malha dif', round(float(np.abs(A - C).max()) * 1000, 2) if A.shape == C.shape else 'tam', 'mods v7', [m.type for m in o.modifiers], 'agora', [m.type for m in c.modifiers], 'mat', [m.name for m in o.data.materials] == [m.name for m in c.data.materials])
for o in list(b.objects): bpy.data.objects.remove(o)
bpy.data.orphans_purge(do_recursive=True)
