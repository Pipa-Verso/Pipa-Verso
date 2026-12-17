import bpy
from mathutils import Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; corpo = bpy.data.objects['Default']
arm.animation_data.action = None
for pb in P: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
bpy.context.view_layer.update()
up = (P['Neck'].head - P['Hips'].head).normalized(); right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized(); fwd = up.cross(right).normalized()
if (P['RightToeBase'].head - P['RightFoot'].head).dot(fwd) < 0: fwd = -fwd
L1 = (P['RightForeArm'].head - P['RightArm'].head).length; L2 = (P['RightHand'].head - P['RightForeArm'].head).length
print("braço", round(L1, 3), "antebraço", round(L2, 3), "mão", round((P['RightHandMiddle3'].head - P['RightHand'].head).length, 3))
print("ombros: largura", round((P['RightArm'].head - P['LeftArm'].head).length, 3), "altura ombro", round(P['RightArm'].head.dot(up), 3), "Spine1", round(P['Spine1'].head.dot(up), 3), "Spine2", round(P['Spine2'].head.dot(up), 3))
dg = bpy.context.evaluated_depsgraph_get(); me = corpo.evaluated_get(dg).to_mesh(); Mc = arm.matrix_world.inverted() @ corpo.matrix_world
c = P['Spine1'].head
for dh in (-0.05, 0.0, 0.05, 0.10):
    h = c.dot(up) + dh
    vs = [Mc @ v.co for v in me.vertices]; band = [v for v in vs if abs(v.dot(up) - h) < 0.01 and abs((v - c).dot(right)) < 0.16]
    if band:
        print(f"altura Spine1{dh:+.2f}: frente {max((v - c).dot(fwd) for v in band):.3f}, costas {min((v - c).dot(fwd) for v in band):.3f}, largura ±{max(abs((v - c).dot(right)) for v in band):.3f}")
print("ombro direito em relação a Spine1: lado", round((P['RightArm'].head - c).dot(right), 3), "frente", round((P['RightArm'].head - c).dot(fwd), 3), "alto", round((P['RightArm'].head - c).dot(up), 3))
