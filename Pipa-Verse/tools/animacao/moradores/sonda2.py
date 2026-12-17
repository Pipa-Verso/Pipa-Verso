import bpy
LIB="D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lib_corpo.py"
exec(compile(open(LIB,encoding="utf-8").read(),LIB,"exec"),globals())
for pb in G.pose.bones: pb.matrix_basis=FIMB[pb.name]
upd()
vs,_,fv,_=malha(); h=P("Head")
cab=[v for i,v in enumerate(vs) if DONO[i].startswith("Head")]+fv
def ext(vv):
    f=[(v-h).dot(F) for v in vv]; l=[(v-h).dot(L) for v in vv]; z=[(v-h).z for v in vv]
    return [round(min(f),3),round(max(f),3)],[round(min(l),3),round(max(l),3)],[round(min(z),3),round(max(z),3)]
print("cabeça (rel Head) F,L,Z:", ext(cab), "n", len(cab))
print("objetos visíveis:", [o.name for o in bpy.data.objects if o.type=='MESH' and o.visible_get()][:20])
print("pai Default:", bpy.data.objects["Default"].parent, [m.type for m in bpy.data.objects["Default"].modifiers])
