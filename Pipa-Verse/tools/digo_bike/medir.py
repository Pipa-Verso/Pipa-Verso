import bpy
from mathutils import Vector
g = bpy.data.objects["Genies"]; d = bpy.data.objects["Digo_rig"]
print("Genies obj", tuple(g.location), tuple(g.rotation_euler), g.scale[:], "acao", g.animation_data.action.name if g.animation_data and g.animation_data.action else None)
for n in ("Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "LeftArm", "LeftForeArm", "LeftHand", "Head"):
    b = g.data.bones[n]
    print("G", n, tuple(round(v, 3) for v in g.matrix_world @ b.head_local), "len", round(b.length * g.scale.x, 3))
for o in bpy.data.objects:
    if o.name.startswith(("BMX", "Bike")) or (o.parent and o.parent.name.startswith("BMX")):
        a = o.animation_data.action.name if o.animation_data and o.animation_data.action else None
        print("obj", o.name, "pai", o.parent.name if o.parent else None, "acao", a, "acao_pedalar", o.get("acao_pedalar"), "vis", not o.hide_get())
print("cena", bpy.context.scene.frame_start, bpy.context.scene.frame_end, bpy.context.scene.render.fps)
for n in ("pedalar_sentado_bmx_APROVADA", "pedalar_bmx_APROVADA", "parado_bmx_APROVADA", "montar_bmx_APROVADA", "montar_bmx_bike_APROVADA"):
    a = bpy.data.actions[n]; print(n, tuple(a.frame_range))
