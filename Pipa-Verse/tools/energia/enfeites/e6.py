import bpy, mathutils
ETAPAS = ["tenis"]
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites\gerar_enfeites.py", encoding="utf-8").read(), "gerar_enfeites.py", "exec"))
bpy.ops.wm.save_mainfile()
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites\foto_lib.py", encoding="utf-8").read())
ref = bpy.data.objects["Ref_Predios_Vila_LN"]; ref.hide_viewport = True
for n in ("Tenis_Vila_1", "Tenis_LN_1"):
    t = bpy.data.objects[n].matrix_world.translation
    print(foto("e_" + n, (t.x, t.y, t.z - 0.35), 1.6, 88, 0, 50, 1400, 900, material=False))
    print(foto("e_" + n + "_b", (t.x, t.y, t.z - 0.35), 1.6, 85, 90, 50, 1400, 900, material=False))
ref.hide_viewport = False
