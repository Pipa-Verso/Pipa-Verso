import bpy, math
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]
print("ação corpo:", G.animation_data.action.name if G.animation_data and G.animation_data.action else None, "| ação bike:", BR.animation_data.action.name if BR.animation_data and BR.animation_data.action else None, "| quadro", sc.frame_current, "| tocando", bpy.context.screen.is_animation_playing)
novas = [a.name for a in bpy.data.actions if a.name.startswith(("bmx_pulo", "bmx_aterr", "bmx_subir", "bmx_descer", "rodada"))]
print("ações novas:", novas)
antes = BR.animation_data.action if BR.animation_data else None
for n in novas:
    if not n.endswith("_bike"): continue
    BR.animation_data.action = bpy.data.actions[n]; fr = bpy.data.actions[n].frame_range; pm = 0; qm = 0; hm = 0
    sc.frame_set(0); M0 = BR.matrix_world.copy()
    for f in range(int(fr[0]), int(fr[1]) + 1):
        sc.frame_set(f); M = BR.matrix_world @ M0.inverted(); fw = M.to_3x3() @ Vector((0, -1, 0)); p = math.degrees(math.atan2(fw.z, (fw.x ** 2 + fw.y ** 2) ** 0.5))
        if abs(p) > abs(pm): pm, qm = p, f
        hm = max(hm, M.translation.z)
    print(f"{n}: pitch máx {pm:+.0f}° no q{qm}, altura máx {hm*100:.0f} cm, {int(fr[1])+1} q")
BR.animation_data.action = antes; sc.frame_set(0)
