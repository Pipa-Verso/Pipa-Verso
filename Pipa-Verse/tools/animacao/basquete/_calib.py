# calibração dos sinais: coluna, pé, braço — para o gerador usar as mesmas convenções do biomecanica.py
import bpy, math
from mathutils import Vector, Quaternion
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
arm = bpy.data.objects['Genies']; P = arm.pose.bones; W = arm.matrix_world
arm.animation_data.action = None
def zerar():
    for pb in P: pb.rotation_mode='QUATERNION'; pb.location=(0,0,0); pb.rotation_quaternion=(1,0,0,0); pb.scale=(1,1,1)
    bpy.context.view_layer.update()
def girar_em(pb, eixo, ang):
    m = pb.matrix.copy(); q = Quaternion(eixo.normalized(), ang)
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r; bpy.context.view_layer.update()
zerar(); bio = Biomecanica(arm)
PH = lambda b: W @ P[b].head
up0 = (PH('Neck') - PH('Hips')).normalized(); right0 = PH('RightUpLeg') - PH('LeftUpLeg'); right0 = (right0 - up0*right0.dot(up0)).normalized()
fwd0 = up0.cross(right0).normalized()
if (PH('RightToeBase') - PH('RightFoot')).dot(fwd0) < 0: fwd0 = -fwd0
UP = Vector((0,0,1)); FWD = (fwd0 - UP*fwd0.z).normalized(); RIGHT = FWD.cross(UP).normalized()
if RIGHT.dot(right0) < 0: RIGHT = -RIGHT
print("FWD", tuple(round(x,2) for x in FWD), "RIGHT", tuple(round(x,2) for x in RIGHT))
m0 = bio.medir(); print("repouso:", {k: round(v,1) for k,v in m0.items() if abs(v) > 1})
for osso, eixo, nome in (('Spine','RIGHT','coluna_flex'),('RightFoot','RIGHT','Right_tornozelo'),('RightArm','RIGHT','Right_ombro_flex'),('RightForeArm','RIGHT','Right_cotovelo_flex'),('RightHand','RIGHT','Right_punho'),('RightUpLeg','RIGHT','Right_quadril_flex'),('Neck','RIGHT','pescoco_flex'),('Hips','UP','coluna_rot')):
    zerar(); girar_em(P[osso], RIGHT if eixo=='RIGHT' else UP, math.radians(10)); m = bio.medir()
    print(f"{osso} +10° em {eixo} -> {nome} {m[nome]:+.1f}  (outros que mudaram: {[ (k, round(v-m0[k],1)) for k,v in m.items() if abs(v-m0[k])>2 and k!=nome][:4]})")
zerar()
