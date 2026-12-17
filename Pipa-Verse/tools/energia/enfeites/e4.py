import bpy
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites\foto_lib.py", encoding="utf-8").read())
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D': a.spaces.active.shading.color_type = 'TEXTURE'
def p(n): return tuple(bpy.data.objects[n].matrix_world.translation)
t = p("Tenis_Vila_1"); print(foto("e_tenis_perto", (t[0], t[1], t[2] - 0.35), 1.6, 80, 20, 50, 1400, 900, material=False))
t = p("Tenis_LN_1"); print(foto("e_tenis_rua", (t[0], t[1], t[2] - 2.5), 9.0, 84, 160, 35, 1400, 900, material=False))
o = bpy.data.objects["Rabiola_Vila_02"]; import mathutils
cs = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]; c = sum(cs, mathutils.Vector()) / 8
print(foto("e_rabiola_perto", (c.x, c.y, c.z), 2.6, 85, 60, 50, 1400, 900, material=False))
o = bpy.data.objects["Rabiola_LN_03"]; cs = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]; c = sum(cs, mathutils.Vector()) / 8
print(foto("e_rabiola_ln", (c.x, c.y, c.z), 6.0, 82, 200, 35, 1400, 900, material=False))
