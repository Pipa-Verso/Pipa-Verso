import bpy
a = bpy.data.objects['Esq_Digo_genies']
for n in ['LeftUpLegTwist1Bind','LeftUpLegTwist2Bind','LeftUpLegTwist3Bind','LeftLegTwist1Bind','LeftLegTwist3Bind','LeftFootBind','LeftHandBind','LeftHandThumb1Bind','LeftHandThumb2Bind','LeftHandThumb3Bind','LeftHandIndex1Bind','LeftHandIndex2Bind','LeftHandIndex3Bind','LeftHandMiddle1Bind','LeftHandMiddle2Bind','LeftHandMiddle3Bind','LeftHandRing1Bind','LeftHandRing2Bind','LeftHandRing3Bind','LeftHandPinky1Bind','LeftHandPinky2Bind','LeftHandPinky3Bind','LeftForeArmTwist1Bind','LeftArmTwist1Bind','HipsBind','SpineBind','Spine1Bind','Spine2Bind','NeckBind','HeadBind']:
    b = a.data.bones[n]; print(n, [round(x,4) for x in b.head_local])
# ponta dos dedos: vértice mais longe do punho entre os pesos do 3º osso
o = bpy.data.objects['Digo_genies_6_pele']; import numpy as np
P = np.array([v.co[:] for v in o.data.vertices])
for f in ['Thumb','Index','Middle','Ring','Pinky']:
    g = o.vertex_groups['LeftHand' + f + '3Bind'].index
    ids = [v.index for v in o.data.vertices if any(e.group == g and e.weight > 0.5 for e in v.groups)]
    h = np.array(a.data.bones['LeftHandBind'].head_local)
    q = P[ids]; i = np.argmax(np.linalg.norm(q - h, axis=1)); print('ponta', f, q[i].round(4))
