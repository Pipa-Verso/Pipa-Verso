import bpy, time
t = time.time()
for a in bpy.context.window_manager.windows[0].screen.areas:
    if a.type == 'VIEW_3D':
        for s in a.spaces:
            if s.type == 'VIEW_3D': s.shading.type = 'SOLID'; s.shading.color_type = 'MATERIAL'; s.clip_end = 20000
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/uniao/foto_camera.py", encoding="utf-8").read()
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "VISTA": "topo", "FOTO": "layout_topo", "MODO": "SOLID", "COR": "MATERIAL", "ESCALA": 1500, "CENTRO": (370, 235)})
print("foto em %.0fs" % (time.time() - t))
