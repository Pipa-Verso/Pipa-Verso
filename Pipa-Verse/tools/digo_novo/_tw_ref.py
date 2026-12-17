import bpy, math
from mathutils import Vector
R = bpy.data.objects["Digo_novo_rig"]; PB = R.pose.bones; sc = bpy.context.scene
def tw(pai, filho):
    mp = PB[pai].matrix.to_3x3().normalized(); mf = PB[filho].matrix.to_3x3().normalized()
    rp = R.data.bones[pai].matrix_local.to_3x3().normalized(); rf = R.data.bones[filho].matrix_local.to_3x3().normalized()
    xr = mp @ rp.inverted() @ rf @ Vector((1, 0, 0)); yr = mp @ rp.inverted() @ rf @ Vector((0, 1, 0))
    yf = mf @ Vector((0, 1, 0)); xf = mf @ Vector((1, 0, 0)); xs = yr.rotation_difference(yf).to_matrix() @ xr
    return math.degrees(xs.angle(xf)) * (1 if xs.cross(xf).dot(yf) > 0 else -1)
for nome in ("digo_comemorar_APROVADA", "digo_acenar_APROVADA", "digo_falar_APROVADA", "digo_andar_APROVADA", "digo_correr_APROVADA"):
    R.animation_data.action = bpy.data.actions[nome]; f0, f1 = map(int, R.animation_data.action.frame_range); m = 0; fm = 0
    for f in range(f0, f1 + 1, 2):
        sc.frame_set(f); v = max(abs(tw("LeftShoulder", "LeftArm")), abs(tw("RightShoulder", "RightArm")))
        if v > m: m, fm = v, f
    print(nome, "giro máx do braço", round(m), "° no quadro", fm)
