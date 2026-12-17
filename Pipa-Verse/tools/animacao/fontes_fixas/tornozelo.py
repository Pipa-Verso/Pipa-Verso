import bpy, math
from mathutils import Vector, Matrix, Quaternion
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; MW=G.matrix_world
ACAO=sc.get("TZ_ACAO"); APLICAR=bool(sc.get("TZ_APLICAR",1))
DORSI, PLANTAR, DEDO = 20.0, 35.0, 40.0
def upd(): bpy.context.view_layer.update()
def Wm(b): return MW@G.pose.bones[b].matrix
def P(b): return Wm(b).translation.copy()
def setW(b,M): G.pose.bones[b].matrix=MW.inverted()@M; upd()
def rotW(b,q):
    M=Wm(b); p=M.translation.copy(); setW(b,Matrix.Translation(p)@q.to_matrix().to_4x4()@Matrix.Translation(-p)@M)
def fdir(l): return (Wm(l+"Foot").to_3x3().normalized()@FOOT_LOCAL[l]).normalized()
# repouso: ângulo canela/pé e rotação relativa dedo/pé
a=G.animation_data.action; G.animation_data.action=None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
FOOT_LOCAL={}; A0={}; T0={}
for l in ("Left","Right"):
    fw=(P(l+"ToeBase")-P(l+"Foot")).normalized()
    FOOT_LOCAL[l]=Wm(l+"Foot").to_3x3().normalized().inverted()@fw
    s=(P(l+"Foot")-P(l+"Leg")).normalized(); A0[l]=math.degrees(s.angle(fw))
    T0[l]=(Wm(l+"Foot").to_3x3().normalized().inverted()@Wm(l+"ToeBase").to_3x3().normalized()).to_quaternion()
G.animation_data.action=bpy.data.actions[ACAO]; act=G.animation_data.action
N=int(act.frame_range[1])+1
dados=[]
for f in range(N):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    sc.frame_set(f); upd(); dados.append({pb.name:pb.matrix_basis.copy() for pb in G.pose.bones})
pior=0; lin=[]
for f in range(N):
    for pb in G.pose.bones: pb.matrix_basis=dados[f][pb.name]
    upd(); txt=f"{f:2d}"
    for l in ("Left","Right"):
        s=(P(l+"Foot")-P(l+"Leg")).normalized(); fw=fdir(l)
        ang=math.degrees(s.angle(fw)); pl=A0[l]-ang          # + = ponta para baixo (plantar)
        alvo=max(-DORSI,min(PLANTAR,pl))
        txt+=f" {l[0]} tornozelo {pl:+6.1f}°"
        pior=max(pior,abs(pl-alvo))
        if APLICAR and abs(pl-alvo)>0.1:
            eixo=s.cross(fw).normalized()
            rotW(l+"Foot", Quaternion(eixo, math.radians(pl-alvo)))   # afasta/aproxima a ponta da canela até o limite
        # dedos
        rel=(Wm(l+"Foot").to_3x3().normalized().inverted()@Wm(l+"ToeBase").to_3x3().normalized()).to_quaternion()
        d=T0[l].rotation_difference(rel); dang=math.degrees(d.angle)
        if dang>180: dang=360-dang
        txt+=f" dedo {dang:4.1f}°"
        if APLICAR and dang>DEDO:
            alvo_q=T0[l].slerp(rel, DEDO/dang)
            Mt=Wm(l+"ToeBase"); Rn=(Wm(l+"Foot").to_3x3().normalized()@alvo_q.to_matrix()).to_4x4(); Rn.translation=Mt.translation
            setW(l+"ToeBase",Rn@Matrix.Diagonal(Mt.to_scale().to_4d()))
    lin.append(txt)
    if APLICAR:
        for pb in G.pose.bones:
            if pb.name.endswith("Bind"): continue
            pb.keyframe_insert("location",frame=f)
            pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode=='QUATERNION' else "rotation_euler",frame=f)
sc.frame_set(0)
print(ACAO, "maior excesso corrigido", round(pior,1), "°")
print("\n".join(lin))
