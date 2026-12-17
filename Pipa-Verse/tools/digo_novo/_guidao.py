import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
fk = bpy.data.objects["Forks"]; st = bpy.data.objects["Stem"]
cs = [st.matrix_world @ Vector(c) for c in st.bound_box]; print("stem: z", round(min(c.z for c in cs), 3), "a", round(max(c.z for c in cs), 3), "y", round(min(c.y for c in cs), 3), round(max(c.y for c in cs), 3))
for inc in ((20, 32, 42), (24, 38, 48), (28, 44, 54)):
    zera(); girar("Hips", QX(inc[0]), Vector((0, 0.08, 0.74)) - cab_rest("Hips")); girar("Spine", QX((inc[0] + inc[1]) / 2)); girar("Spine1", QX(inc[1])); girar("Spine2", QX(inc[2]))
    bpy.context.view_layer.update(); om = cab("LeftArm")
    # pulso a 0,40 do ombro, 25° abaixo da horizontal, para a frente; centro da manopla ~5 cm à frente/abaixo do pulso
    pulso = om + 0.40 * Vector((-0.06, -math.cos(math.radians(25)), -math.sin(math.radians(25))))
    grip = pulso + Vector((0, -0.04, -0.03))
    d = grip - MANOPLA["Left"]
    print(inc, "ombro", tuple(round(x, 3) for x in om), "manopla desejada", tuple(round(x, 3) for x in grip), "→ subir %.3f, para trás %.3f" % (d.z, d.y))
zera()
for t in R.animation_data.nla_tracks: t.mute = False
