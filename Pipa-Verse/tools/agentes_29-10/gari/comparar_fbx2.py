import bpy
F={"varrer_ida":r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies/genies_varrer_ida.fbx",
   "andar_vassoura":r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies/genies_andar_vassoura.fbx"}
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; ad=G.animation_data; a0=ad.action; s0=ad.action_slot; nla0=ad.use_nla; f0=sc.frame_current
ad.use_nla=False
OS=["Head","LeftHand","RightHand","LeftHandMiddle3","RightHandIndex3","LeftFoot","RightFoot","LeftForeArm","RightForeArm"]
for acao,arq in F.items():
    antes=set(bpy.data.objects); antesA=set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=arq)
    novos=[o for o in bpy.data.objects if o not in antes]; arm=[o for o in novos if o.type=='ARMATURE'][0]
    a=bpy.data.actions[acao]; ad.action=a; ad.action_slot=a.slots[0]
    N=72 if acao=="varrer_ida" else 36
    def P(ob,n,k):
        sc.frame_set(k); h=ob.matrix_world@ob.pose.bones["Hips"].head
        return {x:(ob.matrix_world@ob.pose.bones[x].head)-h for x in OS}, h
    melhores=[]
    for off in (-1,0,1,2):
        pior=0
        for k in range(2,N-2,5):
            pb,hb=P(G,None,k); pf,hf=P(arm,None,k+off)
            for x in OS: pior=max(pior,(pb[x]-pf[x]).length)
        melhores.append((round(pior*1000,1),off))
    print(acao,"maior diferença de junta (mm, rel. ao quadril) por deslocamento de quadro:",melhores)
    off=min(melhores)[1]
    lst=[]
    for k in range(0,N,6):
        pb,hb=P(G,None,k); pf,hf=P(arm,None,k+off)
        lst.append((k,round(max((pb[x]-pf[x]).length for x in OS)*1000,1),round((hb.z-hf.z)*1000,1)))
    print(acao,"off",off,"(quadro, pior junta mm, dif altura quadril mm):",lst)
    for o in novos: bpy.data.objects.remove(o, do_unlink=True)
    for x in [x for x in bpy.data.actions if x not in antesA]: bpy.data.actions.remove(x)
ad.action=a0; ad.action_slot=s0; ad.use_nla=nla0; sc.frame_set(f0)
print("limpo; NADA salvo")
