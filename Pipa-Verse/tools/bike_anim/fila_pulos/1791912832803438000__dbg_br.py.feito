import bpy
from mathutils import Vector, Matrix
G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]
print("BR loc", tuple(round(c,3) for c in BR.location), "rot", tuple(round(c,3) for c in BR.rotation_euler), "parent", BR.parent, "scale", tuple(round(c,4) for c in BR.scale))
print("Genies loc", tuple(round(c,3) for c in G.matrix_world.translation))
ped = bpy.data.objects["Pedal"]; rep = Matrix([ped["repouso"][i*4:i*4+4] for i in range(4)])
for loc in (BR.location.copy(), G.matrix_world.translation.copy()):
    BR.location = loc; bpy.context.view_layer.update()
    M = BR.matrix_world @ rep; c = sum((M @ Vector(v) for v in ped.bound_box), Vector()) / 8
    print("BR em", tuple(round(x,3) for x in loc), "→ centro do pedal E", tuple(round(x,3) for x in (c - G.matrix_world.translation)))
print("esperado (EIXO0 Left): (0.116, -0.007, 0.140) rel. ao Genies")
