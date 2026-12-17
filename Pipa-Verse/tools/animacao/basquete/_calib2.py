import bpy, math
from mathutils import Vector, Quaternion
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
arm = bpy.data.objects['Genies']; P = arm.pose.bones; W = arm.matrix_world; arm.animation_data.action = None
def zerar():
    for pb in P: pb.rotation_mode='QUATERNION'; pb.location=(0,0,0); pb.rotation_quaternion=(1,0,0,0); pb.scale=(1,1,1)
    bpy.context.view_layer.update()
zerar(); bio = Biomecanica(arm); PH = lambda b: W @ P[b].head
RF0 = P['RightFoot'].matrix.to_3x3().normalized().copy(); T0 = math.degrees((PH('RightFoot') - PH('RightLeg')).angle(PH('RightToeBase') - PH('RightFoot')))
# joelhos dobrados com pés no chão: quadril desce 7 cm (como no drible)
m = P['Hips'].matrix.copy(); m.translation.z -= 0.07; P['Hips'].matrix = m; bpy.context.view_layer.update()
# IK simples: gira coxa e canela para o pé voltar ao lugar (uso o ik2 do gerador copiado)
def girar_seg(pb, filho, novo):
    mm = pb.matrix.copy(); atual = (P[filho].head - pb.head).normalized(); q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ mm.to_3x3().normalized()).to_4x4(); r.translation = mm.translation; pb.matrix = r; bpy.context.view_layer.update()
def ik2(a, b, c, alvo, polo):
    A, B, C = PH(a), PH(b), PH(c); la = (B - A).length; lb = (C - B).length
    d = alvo - A; dist = min(d.length, (la + lb) * 0.985); n = d.normalized()
    ca = max(-1.0, min(1.0, (la*la + dist*dist - lb*lb) / (2*la*dist))); sa = math.sqrt(1 - ca*ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    girar_seg(P[a], b, n*la*ca + pp*la*sa); girar_seg(P[b], c, A + n*dist - PH(b))
alvo = PH('RightFoot') + Vector((0,0,0.07)); ik2('RightUpLeg','RightLeg','RightFoot', alvo, PH('RightUpLeg') + Vector((0,-0.6,0.2)))
# pé: mesma orientação do repouso (plano no chão)
mm = P['RightFoot'].matrix.copy(); r = RF0.to_4x4(); r.translation = mm.translation; P['RightFoot'].matrix = r; bpy.context.view_layer.update()
meu = T0 - math.degrees((PH('RightFoot') - PH('RightLeg')).angle(PH('RightToeBase') - PH('RightFoot')))
print('meu tornozelo (− = ponta p/ cima, lei):', round(meu,1), '| pé plano? toe z - foot z =', round((PH('RightToeBase')-PH('RightFoot')).z,3))
med = bio.medir()
canela = (PH('RightFoot') - PH('RightLeg')).normalized(); pe = (PH('RightToeBase') - PH('RightFoot')).normalized()
print("canela inclinada para a frente?", round(math.degrees(math.asin(-canela.y)),1), "graus (y- = frente)")
print("checker:", {k: round(v,1) for k,v in med.items() if 'Right' in k and ('tornozelo' in k or 'joelho' in k or 'quadril' in k)})
zerar()
