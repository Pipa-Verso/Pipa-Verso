import bpy, json, os, math
from mathutils import Matrix, Vector
OUT=r"D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/gari/export"
FOT=r"D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/gari/fotos_blender"
J=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/"
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; pb=G.pose.bones; bones=G.data.bones; ad=G.animation_data
a0=ad.action; s0=ad.action_slot; nla0=ad.use_nla; f0=sc.frame_current; cam0=sc.camera
ad.use_nla=False
M=Matrix(((-1,0,0),(0,0,1),(0,-1,0)))
BASE=["Hips","Spine","Spine1","Spine2","Neck","Head","LeftShoulder","LeftArm","LeftForeArm","LeftHand","RightShoulder","RightArm","RightForeArm","RightHand","LeftUpLeg","LeftLeg","LeftFoot","LeftToeBase","RightUpLeg","RightLeg","RightFoot","RightToeBase"]
DEDOS=[f"{l}Hand{d}{k}" for l in ("Left","Right") for d in ("Thumb","Index","Middle","Ring","Pinky") for k in (1,2,3)]
TORCAO=[f"{l}{p}Twist{k}Bind" for l in ("Left","Right") for p in ("ForeArm","Arm") for k in (1,2,3)]
OSSOS=[n for n in BASE+DEDOS+TORCAO if n in pb]
S=0.719/0.869
perna=(pb["LeftUpLeg"].bone.head_local-pb["LeftLeg"].bone.head_local).length+(pb["LeftLeg"].bone.head_local-pb["LeftFoot"].bone.head_local).length
B=lambda u: Vector((-u[0],-u[2],u[1]))
# vassoura de conferência (cópia temporária, sem animação)
vref=bpy.data.objects["vassoura"]; vt=vref.copy(); vt.data=vref.data; vt.animation_data_clear(); sc.collection.objects.link(vt); vt.hide_viewport=False; vt.hide_render=False; vt.hide_set(False)
camd=bpy.data.cameras.new("cam_gari_tmp"); cam=bpy.data.objects.new("cam_gari_tmp",camd); sc.collection.objects.link(cam); camd.lens=50; sc.camera=cam
r=sc.render; rx,ry,rp=r.resolution_x,r.resolution_y,r.resolution_percentage; r.resolution_x=900; r.resolution_y=900; r.resolution_percentage=100
esc_ocultos=[o for o in bpy.data.objects if o.name in ("escada_mao_ref","linha_ref") ]
for o in esc_ocultos: o.hide_viewport=True
fotos={"varrer_ida":(0,18,30,48,62),"andar_vassoura":(0,9,18,27)}
for acao,arq in (("varrer_ida","pose_varrer_ida"),("andar_vassoura","pose_andar_vassoura")):
    a=bpy.data.actions[acao]; ad.action=a; ad.action_slot=a.slots[0]
    js=json.load(open(J+acao+".json",encoding="utf-8")); N=js["quadros"]
    rot,quad,cer,cab,lar,pc,pbx=[],[],[],[],[],[],[]
    for k in range(N):
        sc.frame_set(k)
        for n in OSSOS:
            D=pb[n].matrix.to_3x3()@bones[n].matrix_local.to_3x3().inverted()
            q=(M@D@M.transposed()).to_quaternion(); rot+=[round(q.x,6),round(q.y,6),round(q.z,6),round(q.w,6)]
        h=M@pb["Hips"].head; quad+=[round(h.x,5),round(h.y,5),round(h.z,5)]
        fr=js["frames"][k]
        cer+=[round(x*S,5) for x in fr["cerdas_r"]]; cab+=[round(x,6) for x in fr["cabo_r"]]; lar+=[round(x,6) for x in fr["largura_r"]]
        pc.append(round((fr.get("pega_cima") or 0)*S,5)); pbx.append(round((fr.get("pega_baixo") or 0)*S,5))
        if k in fotos[acao]:
            Gw=G.matrix_world
            c=Gw@(B(fr["cerdas_r"])*S); up=(Gw.to_3x3()@B(fr["cabo_r"])).normalized(); lg=(Gw.to_3x3()@B(fr["largura_r"])); lg=(lg-up*lg.dot(up)).normalized()
            R3=Matrix((lg, up.cross(lg), up)).transposed()
            vt.matrix_world=Matrix.Translation(c)@R3.to_4x4()@Matrix.Diagonal((S,S,S,1))
            bpy.context.view_layer.update()
            mD=Gw@pb["RightHand"].head; mE=Gw@pb["LeftHand"].head; alvo=(mD+mE)*0.5 if acao=="varrer_ida" else mD
            fw=Gw.to_3x3()@Vector((0,-1,0)); dr=Gw.to_3x3()@Vector((-1,0,0))
            for vista,off in (("frente",fw*0.55-dr*0.05+Vector((0,0,0.30))),("lado",-dr*0.60+fw*0.20+Vector((0,0,0.25))),("corpo",fw*2.4-dr*0.6+Vector((0,0,0.6)))):
                cam.location=alvo+off; d=alvo-cam.location; cam.rotation_euler=d.to_track_quat('-Z','Y').to_euler(); camd.lens=35 if vista!="corpo" else 50
                r.filepath=f"{FOT}/blender_{acao}_q{k:02d}_{vista}.png"; bpy.ops.render.opengl(write_still=True, view_context=False)
    if False: json.dump(dict(acao=acao,fps=30,quadros=N,ossos=OSSOS,rot=rot,quadril=quad,perna=round(perna,5),escala_json=round(S,5),passo=round(js["passo_ciclo"]*S,5),comprimento_vassoura=round(1.5*S,5),cerdas=cer,cabo=cab,largura=lar,pega_cima=pc,pega_baixo=pbx,
                   nota="rot: rotação de cada osso relativa ao repouso (eixos do Unity, como os gestos); quadril e vassoura no referencial do corpo (x direita, y cima, z frente), em metros deste esqueleto Genies (perna = coxa+canela)"),
              open(os.path.join(OUT,arq+".json"),"w"))
    print(arq,N,"quadros",len(OSSOS),"ossos","quadril0",quad[:3],"quadrilFim",quad[-3:])
print("perna",perna,"S",S)
for o in esc_ocultos: o.hide_viewport=False
bpy.data.objects.remove(vt); bpy.data.objects.remove(cam); bpy.data.cameras.remove(camd)
r.resolution_x,r.resolution_y,r.resolution_percentage=rx,ry,rp; sc.camera=cam0
ad.action=a0; ad.action_slot=s0; ad.use_nla=nla0; sc.frame_set(f0)
