import bpy, mathutils
for n in ("Ref_Chao_Vila", "Ref_Chao_LN"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites\foto_lib.py", encoding="utf-8").read())
ref = bpy.data.objects["Ref_Predios_Vila_LN"]; ref.hide_viewport = True     # fotos de perto sem as caixas de referência na frente
def p(n): return bpy.data.objects[n].matrix_world.translation
for n, yaw in (("Tenis_Vila_1", 0), ("Tenis_LN_1", 0)):
    t = p(n); print(foto("e_" + n, (t.x, t.y, t.z - 0.35), 1.8, 88, yaw, 50, 1400, 900, material=False))
o = bpy.data.objects["Rabiola_LN_03"]; cs = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]; c = sum(cs, mathutils.Vector()) / 8
print(foto("e_rabiola_ln", (c.x, c.y, c.z), 4.0, 88, 30, 35, 1400, 900, material=False))
print(foto("e_rabiola_laco", (c.x, c.y, c.z - 0.3), 0.7, 88, 30, 50, 1400, 900, material=False))
ref.hide_viewport = False
t = p("Tenis_Vila_1"); foto("e_vila_rua", (t.x, t.y, t.z - 3), 22, 82, 100, 28, 1400, 900, material=False)
