import bpy, json
from mathutils import Vector
J=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/"
sc=bpy.context.scene; g=bpy.data.objects['Genies']
ad=g.animation_data; a0=ad.action; s0=ad.action_slot
def W(b): return g.matrix_world @ g.pose.bones[b].head
def fr():
    h=W('RightHand'); Y=(W('RightHandMiddle1')-h).normalized()
    X=W('RightHandPinky1')-W('RightHandIndex1'); X=(X-Y*X.dot(Y)).normalized()
    Z=W('RightHandThumb1')-h; Z=(Z-Y*Z.dot(Y)-X*Z.dot(X)).normalized()
    return h,X,Y,Z
U=lambda p: Vector((-p.x,p.z,-p.y))
for clip in ('varrer_ida','andar_vassoura'):
    ad.action=bpy.data.actions[clip]; ad.action_slot=bpy.data.actions[clip].slots[0]
    js=json.load(open(J+clip+'.json',encoding='utf-8'))
    for f in (0,18,36,54):
        if f>=js['quadros']: continue
        sc.frame_set(f); h,X,Y,Z=fr(); q=js['frames'][f]; c=q['cerdas']
        cer=h+X*c[0]+Y*c[1]+Z*c[2]; o=g.matrix_world.translation
        cb=q['cabo']; up=(X*cb[0]+Y*cb[1]+Z*cb[2]).normalized()
        print(clip,f,"cerdas(mao)->U rel obj",[round(x,3) for x in U(cer-o)],"json cerdas_r",q.get('cerdas_r'),"cabo U",[round(x,3) for x in U(up)],"json",q.get('cabo_r'), "Lpulso U", [round(x,3) for x in U(W('LeftHand')-o)], "Rpulso", [round(x,3) for x in U(W('RightHand')-o)], "root", [round(x,3) for x in U(W('Root')-o)], "quadril", round((W('Hips')-o).z,3))
ad.action=a0; ad.action_slot=s0
