import bpy, os
from mathutils import Vector
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\loja\bau\fotos"
objs = [o for o in bpy.data.collections["Carretel_Vazio"].all_objects if o.type == "MESH"]
pts = [o.matrix_world @ Vector(v) for o in objs for v in o.bound_box]
c = sum(pts, Vector()) / len(pts)
vistas = {"car_34": (0.6, -0.7, 0.35), "car_lado": (0, -1, 0.15), "car_eixo": (1, -0.2, 0.2)}
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != "VIEW_3D": continue
        r3 = a.spaces[0].region_3d
        for nome, d in vistas.items():
            r3.view_location = c; r3.view_distance = 0.40
            r3.view_rotation = Vector(d).normalized().to_track_quat("Z", "Y")
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == "WINDOW"][0]):
                bpy.context.scene.render.filepath = os.path.join(SAIDA, nome + ".png")
                bpy.ops.render.opengl(write_still=True, view_context=True)
        r3.view_rotation = Vector(vistas["car_34"]).normalized().to_track_quat("Z", "Y")
        print("fotos ok"); break
