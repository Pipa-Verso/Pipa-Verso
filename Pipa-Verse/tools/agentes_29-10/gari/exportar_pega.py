import bpy, json, math
from mathutils import Vector, Matrix
OUT=r"D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/gari/pega_blender.json"
J=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/"
sc=bpy.context.scene; g=bpy.data.objects['Genies']; v=bpy.data.objects['vassoura']; corpo=bpy.data.objects['Default']
R=0.0226
acao_orig=g.animation_data.action; slot_orig=g.animation_data.action_slot
vac_orig=v.animation_data.action if v.animation_data else None
grupos={}
for lado in ('Left','Right'):
    idx=[vg.index for vg in corpo.vertex_groups if vg.name.startswith(lado+'Hand')]
    grupos[lado]=set(idx)
maos={'Left':[], 'Right':[]}
for p in corpo.data.vertices:
    for e in p.groups:
        for lado in ('Left','Right'):
            if e.group in grupos[lado] and e.weight>0.3: maos[lado].append(p.index); break
print("vertices mao", {k:len(x) for k,x in maos.items()})
def W(b): return g.matrix_world @ g.pose.bones[b].head
def eixos_mao(l):
    h=W(l+'Hand'); Y=(W(l+'HandMiddle1')-h).normalized()
    X=W(l+'HandPinky1')-W(l+'HandIndex1'); X=(X-Y*X.dot(Y)).normalized()
    return h,X,Y
def mao_frame_R():
    h=W('RightHand'); Y=(W('RightHandMiddle1')-h).normalized()
    X=W('RightHandPinky1')-W('RightHandIndex1'); X=(X-Y*X.dot(Y)).normalized()
    Z=W('RightHandThumb1')-h; Z=(Z-Y*Z.dot(Y)-X*Z.dot(X)).normalized()
    return h,X,Y,Z
res={'raio_cabo':R}
for clip in ('varrer_ida','andar_vassoura'):
    g.animation_data.action=bpy.data.actions[clip]; g.animation_data.action_slot=bpy.data.actions[clip].slots[0]
    if clip=='varrer_ida': v.animation_data.action=bpy.data.actions['vassouraAction.010']; v.animation_data.action_slot=bpy.data.actions['vassouraAction.010'].slots[0]
    js=json.load(open(J+clip+'.json',encoding='utf-8'))
    n=js['quadros']; lst=[]
    for f in range(n):
        sc.frame_set(f)
        if clip=='andar_vassoura':
            # vassoura pelo referencial da mão direita do json (o mesmo do Unity, ColocarVassoura)
            h,X,Y,Z=mao_frame_R(); fr=js['frames'][f]
            c=fr['cerdas']; cb=fr['cabo']; la=fr['largura']
            cer=h+X*c[0]+Y*c[1]+Z*c[2]; up=(X*cb[0]+Y*cb[1]+Z*cb[2]).normalized(); lg=(X*la[0]+Y*la[1]+Z*la[2]); lg=(lg-up*lg.dot(up)).normalized()
        else:
            M=v.matrix_world; cer=M.translation.copy(); up=(M.to_3x3()@Vector((0,0,1))).normalized(); lg=(M.to_3x3()@Vector((1,0,0))); lg=(lg-up*lg.dot(up)).normalized()
            # conferência: o mesmo pelo json da mão
            h,X,Y,Z=mao_frame_R(); fr=js['frames'][f]; c=fr['cerdas']; cerJ=h+X*c[0]+Y*c[1]+Z*c[2]
        tr=up.cross(lg)
        def B(p): d=p-cer; return [d.dot(up), d.dot(lg), d.dot(tr)]
        def Bv(d): return [d.dot(up), d.dot(lg), d.dot(tr)]
        ev=corpo.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); mw=corpo.matrix_world
        q={'f':f}
        for l in ('Left','Right'):
            h,X,Y=eixos_mao(l)
            q[l]={'pulso':B(h),'Y':Bv(Y),'X':Bv(X)}
            best=9; bt=0
            for i in maos[l]:
                p=mw@me.vertices[i].co; d=p-cer; t=d.dot(up)
                if t<0.24 or t>1.49: continue
                rad=(d-up*t).length-R
                if rad<best: best=rad; bt=t
            q[l]['gap_mm']=round(best*1000,1); q[l]['t']=round(bt,3)
        ev.to_mesh_clear()
        if clip=='varrer_ida': q['conf_cerdas_json_mm']=round((cerJ-cer).length*1000,1)
        q['quadril_z']=round((g.matrix_world@g.pose.bones['Hips'].head).z,4)
        lst.append(q)
    res[clip]=lst
    print(clip, "gapL", min(x['Left']['gap_mm'] for x in lst), max(x['Left']['gap_mm'] for x in lst), "gapR", min(x['Right']['gap_mm'] for x in lst), max(x['Right']['gap_mm'] for x in lst))
    if clip=='varrer_ida': print("conf json", max(x['conf_cerdas_json_mm'] for x in lst))
    print("quadril", lst[0]['quadril_z'], "L0",lst[0]['Left'],"R0",lst[0]['Right'])
# medidas do esqueleto em repouso
sc.frame_set(0)
d=lambda a,b:(W(a)-W(b)).length
res['medidas']={k:round(d(*k.split('>')),4) for k in ['LeftHand>LeftHandMiddle1','LeftForeArm>LeftHand','LeftArm>LeftForeArm','LeftUpLeg>LeftLeg','LeftLeg>LeftFoot','Hips>Head']}
print(res['medidas'])
json.dump(res,open(OUT,'w'),indent=0)
g.animation_data.action=acao_orig; g.animation_data.action_slot=slot_orig
if v.animation_data: v.animation_data.action=vac_orig
