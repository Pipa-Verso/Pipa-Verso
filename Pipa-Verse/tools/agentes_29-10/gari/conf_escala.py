import bpy, json
from mathutils import Vector
J=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/"
sc=bpy.context.scene; g=bpy.data.objects['Genies']; corpo=bpy.data.objects['Default']
ad=g.animation_data; a0=ad.action; s0=ad.action_slot
R=0.0226
def W(b): return g.matrix_world @ g.pose.bones[b].head
def fr():
    h=W('RightHand'); Y=(W('RightHandMiddle1')-h).normalized()
    X=W('RightHandPinky1')-W('RightHandIndex1'); X=(X-Y*X.dot(Y)).normalized()
    Z=W('RightHandThumb1')-h; Z=(Z-Y*Z.dot(Y)-X*Z.dot(X)).normalized()
    return h,X,Y,Z
B=lambda p: Vector((-p.x,-p.z,p.y))   # Unity corpo -> Blender
maos={'Left':[], 'Right':[]}
gi={vg.index:vg.name for vg in corpo.vertex_groups}
for p in corpo.data.vertices:
    for e in p.groups:
        n=gi[e.group]
        for l in maos:
            if n.startswith(l+'Hand') and e.weight>0.3: maos[l].append(p.index)
for S in (0.719/0.869, 1.0):
  for clip in ('varrer_ida','andar_vassoura'):
    ad.action=bpy.data.actions[clip]; ad.action_slot=bpy.data.actions[clip].slots[0]
    js=json.load(open(J+clip+'.json',encoding='utf-8'))
    pior={'Left':(-9,9),'Right':(-9,9)}; dif=0
    gl=[];gr=[]
    for f in range(0,js['quadros'],3):
        sc.frame_set(f); q=js['frames'][f]; o=g.matrix_world.translation
        cer=o+B(Vector(q['cerdas_r']))*S; up=B(Vector(q['cabo_r'])).normalized()
        h,X,Y,Z=fr(); c=q['cerdas']; cerM=h+(X*c[0]+Y*c[1]+Z*c[2])*S; dif=max(dif,(cerM-cer).length)
        ev=corpo.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); mw=corpo.matrix_world
        for l in maos:
            best=9
            for i in maos[l]:
                d=mw@me.vertices[i].co-cer; t=d.dot(up)
                if t<0.24*S or t>1.49: continue
                best=min(best,(d-up*t).length-R)
            (gl if l=='Left' else gr).append(round(best*1000,1))
        ev.to_mesh_clear()
    print("S",round(S,3),clip,"dif cerdas mao x corpo mm",round(dif*1000,1),"gapE",gl,"gapD",gr)
ad.action=a0; ad.action_slot=s0
