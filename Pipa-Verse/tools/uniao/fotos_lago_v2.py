import bpy
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/uniao/foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "COR": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
# coordenadas do Blender (x, y=norte, z); o lago fica em (-112, -232)
f(VISTA="persp", FOTO="lago2_margem", MODO="MATERIAL", POS=(-40, -185, 6), ALVO=(-110, -232, -1))
f(VISTA="persp", FOTO="lago2_alto", MODO="MATERIAL", POS=(-20, -120, 70), ALVO=(-120, -240, 0))
f(VISTA="persp", FOTO="lago2_pedras", MODO="MATERIAL", POS=(-175, -170, 5), ALVO=(-200, -205, 0))
# volta o viewport para SOLIDO: trocar malhas com o EEVEE no viewport derruba o Blender (crash 05/10 19h04 em VelocityModule)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            for s_ in a.spaces:
                if s_.type == 'VIEW_3D': s_.shading.type = 'SOLID'; s_.region_3d.view_perspective = 'PERSP'
