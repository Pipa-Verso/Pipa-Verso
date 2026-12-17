import bpy, json
from mathutils import Vector
J=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/"
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; ad=G.animation_data; a0=ad.action; s0=ad.action_slot; f0=sc.frame_current
S=0.719/0.869; B=lambda u: Vector((-u[0],-u[2],u[1]))
def W(n): return G.matrix_world@G.pose.bones[n].head
def anat(l):
    h=W(l+"Hand"); Y=(W(l+"HandMiddle1")-h); Lm=Y.length; Y.normalize()
    X=W(l+"HandPinky1")-W(l+"HandIndex1"); X=(X-Y*X.dot(Y)).normalized()
    Z=Y.cross(X) if l=="Right" else -Y.cross(X)
    return h,X,Y,Z,Lm
a=bpy.data.actions["varrer_ida"]; ad.action=a; ad.action_slot=a.slots[0]
js=json.load(open(J+"varrer_ida.json",encoding="utf-8"))
for k in (0,12,18,30,48,60):
    sc.frame_set(k); fr=js["frames"][k]; Gw=G.matrix_world
    c=Gw@(B(fr["cerdas_r"])*S); up=(Gw.to_3x3()@B(fr["cabo_r"])).normalized()
    out=[]
    for l in ("Right","Left"):
        h,X,Y,Z,Lm=anat(l); t=(h-c).dot(up); P=c+up*t; d=P-h
        # ponto do eixo mais perto do centro da palma (base dos dedos)
        base=(W(l+"HandIndex1")+W(l+"HandPinky1"))*0.5
        tb=(base-c).dot(up); Pb=c+up*tb; db=Pb-base
        out.append(f"{l}: eixo↔punho {[round(d.dot(X)/Lm,3),round(d.dot(Y)/Lm,3),round(d.dot(Z)/Lm,3)]} | eixo↔baseDedos dist={db.length*1000:.0f}mm comp(X,Y,Z)/Lm={[round(db.dot(X)/Lm,3),round(db.dot(Y)/Lm,3),round(db.dot(Z)/Lm,3)]} t={tb:.3f} Lm={Lm:.4f}")
    print(k," || ".join(out))
ad.action=a0; ad.action_slot=s0; sc.frame_set(f0)
