import bpy, os
from mathutils import Vector
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\loja\bau\fotos"
os.makedirs(SAIDA, exist_ok=True)
vistas = {"34_frente": (0.5, -0.78, 0.38), "lado": (1, -0.15, 0.25), "cima": (0.3, -0.5, 1.0), "tras": (-0.5, 0.8, 0.35)}
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != "VIEW_3D": continue
        r3 = a.spaces[0].region_3d
        for nome, d in vistas.items():
            r3.view_location = Vector((0, 0, 0.34)); r3.view_distance = 1.6
            r3.view_rotation = Vector(d).normalized().to_track_quat("Z", "Y")
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == "WINDOW"][0]):
                bpy.context.scene.render.filepath = os.path.join(SAIDA, nome + ".png")
                bpy.ops.render.opengl(write_still=True, view_context=True)
        r3.view_rotation = Vector(vistas["34_frente"]).normalized().to_track_quat("Z", "Y")
        print("fotos ok"); break
