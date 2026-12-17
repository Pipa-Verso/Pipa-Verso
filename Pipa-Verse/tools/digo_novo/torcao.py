ACOES=["digo_frustrado"]
# Torção real (graus) de cada antebraço em relação ao braço e da mão em relação ao antebraço, por quadro.
import bpy, math
from mathutils import Vector
R = bpy.data.objects["Digo_novo_rig"]; PB = R.pose.bones; sc = bpy.context.scene
def tw(pai, filho):
    mp = PB[pai].matrix.to_3x3().normalized(); mf = PB[filho].matrix.to_3x3().normalized()
    rp = R.data.bones[pai].matrix_local.to_3x3().normalized(); rf = R.data.bones[filho].matrix_local.to_3x3().normalized()
    # eixo X do filho no repouso, levado pelo pai (sem dobra), depois pela dobra mínima até o Y atual do filho
    x_rest_em_pai = mp @ rp.inverted() @ rf @ Vector((1, 0, 0)); y_rest_em_pai = mp @ rp.inverted() @ rf @ Vector((0, 1, 0))
    yf = mf @ Vector((0, 1, 0)); xf = mf @ Vector((1, 0, 0))
    x_sem = y_rest_em_pai.rotation_difference(yf).to_matrix() @ x_rest_em_pai
    a = math.degrees(x_sem.angle(xf)); s = 1 if x_sem.cross(xf).dot(yf) > 0 else -1
    return s * a
for nome in globals().get("ACOES", ["digo_frustrado"]):
    R.animation_data.action = bpy.data.actions[nome]; f0, f1 = map(int, R.animation_data.action.frame_range)
    m = {}
    for f in range(f0, f1 + 1, 2):
        sc.frame_set(f)
        for L in ("Left", "Right"):
            for p, c in ((f"{L}Arm", f"{L}ForeArm"), (f"{L}ForeArm", f"{L}Hand")):
                v = tw(p, c)
                if abs(v) > abs(m.get(c, (0, 0))[0]): m[c] = (round(v), f)
    print(nome, m)
