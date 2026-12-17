import bpy
LIB="D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_corpo.py"
exec(compile(open(LIB,encoding="utf-8").read(),LIB,"exec"),globals())
print("O",O,"F",F,"L",L,"X_PE",round(X_PE,3),"LAT",round(LAT_FIM,3),"X_FIM",round(X_FIM,3),"HZ_FIM",round(HZ_FIM,3))
for pb in G.pose.bones: pb.matrix_basis=FIMB[pb.name]
upd()
def rel(b): v=P(b)-O; return (round(v.dot(F),3), round(v.dot(L),3), round(v.z,3))
for b in ("Hips","Spine2","Neck","Head","LeftArm","LeftForeArm","LeftHand","LeftUpLeg","LeftLeg","LeftFoot","RightFoot"): print(b, rel(b))
print("COXA",round(COXA,3),"CANELA",round(CANELA,3))
print("topo cabeça", round(max((v.z for v in malha()[0]),default=0),3))
