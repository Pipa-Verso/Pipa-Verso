import bpy, math
from mathutils import Matrix
F={"varrer_ida":r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies/genies_varrer_ida.fbx",
   "andar_vassoura":r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies/genies_andar_vassoura.fbx"}
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; ad=G.animation_data; a0=ad.action; s0=ad.action_slot; nla0=ad.use_nla; f0=sc.frame_current
ad.use_nla=False
OS=["Hips","Spine2","Head","LeftArm","LeftForeArm","LeftHand","RightArm","RightForeArm","RightHand","LeftHandIndex2","RightHandMiddle2","LeftUpLeg","LeftLeg","RightFoot"]
for acao,arq in F.items():
    antes=set(bpy.data.objects); antesA=set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=arq, automatic_bone_orientation=False)
    novos=[o for o in bpy.data.objects if o not in antes]; arm=[o for o in novos if o.type=='ARMATURE'][0]
    fa=arm.animation_data.action if arm.animation_data else None
    print(acao,"fbx arm",arm.name,"esc",tuple(round(x,3) for x in arm.scale),"rot",tuple(round(x,3) for x in arm.rotation_euler),"acao",fa.name if fa else None, tuple(fa.frame_range) if fa else None, "ossos", len(arm.data.bones))
    a=bpy.data.actions[acao]; ad.action=a; ad.action_slot=a.slots[0]
    fr0=int(fa.frame_range[0]) if fa else 0
    pior=0; piorO=None; difq=[]
    for k in range(0,72 if acao=="varrer_ida" else 36,3):
        sc.frame_set(k)
        R={n:(G.matrix_world@G.pose.bones[n].matrix).to_3x3().normalized()@G.data.bones[n].matrix_local.to_3x3().inverted() for n in OS}
        hg=G.matrix_world@G.pose.bones["Hips"].head
        sc.frame_set(k+fr0)
        Rf={}
        for n in OS:
            pbn=arm.pose.bones.get(n)
            if pbn is None: continue
            Rf[n]=(arm.matrix_world@pbn.matrix).to_3x3().normalized()@arm.data.bones[n].matrix_local.to_3x3().inverted()
        # comparação relativa ao quadril (tira orientação global do objeto importado)
        for n in Rf:
            q=((R["Hips"].inverted()@R[n]).to_quaternion()).rotation_difference((Rf["Hips"].inverted()@Rf[n]).to_quaternion())
            ang=math.degrees(q.angle); ang=min(ang,360-ang)
            if ang>pior: pior=ang; piorO=(n,k)
        hf=arm.matrix_world@arm.pose.bones["Hips"].head
        difq.append(round(hg.z,3)); difq.append(round(hf.z,3))
    print(acao,"maior diferença de rotação (rel. ao quadril) blend x fbx:",round(pior,2),"graus em",piorO,"| altura quadril blend/fbx",difq[:6])
    for o in novos: bpy.data.objects.remove(o, do_unlink=True)
    for x in [x for x in bpy.data.actions if x not in antesA]: bpy.data.actions.remove(x)
ad.action=a0; ad.action_slot=s0; ad.use_nla=nla0; sc.frame_set(f0)
print("limpo; objetos importados removidos; NADA salvo")
