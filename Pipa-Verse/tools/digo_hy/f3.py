import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy"); import foto_lib as fl; importlib.reload(fl)
novos = [bpy.data.objects[f'c4_{s}'] for s in (12345, 777, 2024)]
for o in bpy.data.objects: o.hide_set(True)
for o in novos:
    o.hide_set(False); print(o.name, [round(v, 3) for v in o.dimensions])
    c = o.matrix_world @ (sum((__import__('mathutils').Vector(b) for b in o.bound_box), __import__('mathutils').Vector()) / 8)
    for nm, yaw, p in [('frente', 0, 0), ('lado', 90, 0), ('costas', 180, 0), ('tres4', 35, 10), ('cima_tras', 150, 35)]:
        fl.render(f'c4_{o.name}_{nm}', (c.x, c.y, c.z), 1.45 * max(o.dimensions), yaw, p, modo='SOLID', lente=50, res=(800, 800))
    o.hide_set(True)
for o in novos: o.hide_set(False)
