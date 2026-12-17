import bpy
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/lago/foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "COR": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
f(VISTA="persp", FOTO="v3_foz", MODO="MATERIAL", POS=(-95, -262, 9), ALVO=(-118, -300, 0))
f(VISTA="persp", FOTO="v3_riacho", MODO="MATERIAL", POS=(-108, -330, 14), ALVO=(-150, -400, 8))
f(VISTA="persp", FOTO="v3_margem", MODO="MATERIAL", POS=(-175, -170, 5), ALVO=(-200, -205, 0))
f(VISTA="persp", FOTO="v3_alto", MODO="MATERIAL", POS=(-20, -150, 75), ALVO=(-130, -280, 0))
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            for s_ in a.spaces:
                if s_.type == 'VIEW_3D': s_.shading.type = 'SOLID'; s_.region_3d.view_perspective = 'PERSP'
