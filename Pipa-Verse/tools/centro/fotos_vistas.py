import bpy
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy}; g.update(k); exec(compile(CODE, "f", "exec"), g)
f(VISTA="topo", FOTO="vista_topo")
f(VISTA="persp", FOTO="vista_sul", POS=(0, -330, 140), ALVO=(0, -10, 10))
f(VISTA="persp", FOTO="vista_norte", POS=(0, 330, 140), ALVO=(0, 10, 10))
f(VISTA="persp", FOTO="vista_leste", POS=(330, 0, 140), ALVO=(10, 0, 10))
f(VISTA="persp", FOTO="vista_oeste", POS=(-330, 0, 140), ALVO=(-10, 0, 10))
f(VISTA="persp", FOTO="vista_bulevar", POS=(-150, -13, 1.7), ALVO=(0, -13, 5))
# deixa o viewport do Eduardo enquadrado na vista sul (sem câmera)
for a in bpy.context.window_manager.windows[0].screen.areas:
    if a.type == 'VIEW_3D':
        r3 = a.spaces[0].region_3d if a.spaces[0].type == 'VIEW_3D' else [s for s in a.spaces if s.type == 'VIEW_3D'][0].region_3d
        r3.view_perspective = 'CAMERA'
