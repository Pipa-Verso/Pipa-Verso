import bpy
from mathutils import Vector
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
for m in bpy.data.materials:
    if m.use_nodes:
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image and n.image.name.startswith("LeafSet"):
                m.surface_render_method = 'DITHERED'; m.blend_method = 'CLIP' if hasattr(m, "blend_method") else None
p = [o for o in bpy.data.objects if o.name.startswith("Palmeira_")][40]; t = p.matrix_world.translation
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": "perto_palmeira", "POS": tuple(t + Vector((12, -12, 6))), "ALVO": tuple(t + Vector((0, 0, 4)))})
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": "rua_olho", "POS": (4.0, -150.0, 1.7), "ALVO": (4.0, 0.0, 6.0)})
