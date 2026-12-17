import bpy, time
MODO = "nada"; PROVA = True; PROVA_QS = (0,)
p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lote5_b.py"
g_ = {"__name__": "__fila__", "bpy": bpy, "MODO": MODO, "PROVA": True, "PROVA_QS": (0,)}
try: exec(compile(open(p, encoding="utf-8").read(), p, "exec"), g_)
except SystemExit: pass
from mathutils import Vector
G=g_["G"]; comp=g_["comp"]; SH0=g_["SH0"]; ROSTO=g_["ROSTO"]; F=g_["F"]; U=g_["U"]
for pb in G.pose.bones: pb.matrix_basis = g_["FIMB"][pb.name].copy()
bpy.context.view_layer.update()
dg=bpy.context.evaluated_depsgraph_get(); ev=ROSTO.evaluated_get(dg); me=ev.to_mesh(); M=ROSTO.matrix_world
vs=[M@v.co for v in me.vertices]; ev.to_mesh_clear()
hz=g_["P"]("Head").z
print("Head", tuple(round(x,3) for x in comp("Right", g_["P"]("Head")-SH0["Right"])), "Neck", tuple(round(x,3) for x in comp("Right", g_["P"]("Neck")-SH0["Right"])))
for dz in (-0.06,-0.04,-0.02,0.0,0.03,0.06,0.10):
    band=[v for v in vs if abs(v.z-(hz+dz))<0.006]
    if not band: continue
    fr=max(band,key=lambda v:v.dot(F)); bk=min(band,key=lambda v:v.dot(F))
    print("dz",dz,"frente", tuple(round(x,3) for x in comp("Right", fr-SH0["Right"])),"tras", tuple(round(x,3) for x in comp("Right", bk-SH0["Right"])))
# corpo (cabelo/nuca) atras da cabeca
C=g_["MESH"]; ev=C.evaluated_get(dg); me=ev.to_mesh(); M=C.matrix_world; DONO=g_["DONO"]
vv=[(M@v.co,DONO[i]) for i,v in enumerate(me.vertices) if DONO[i].startswith(("Head","Neck"))]; ev.to_mesh_clear()
for dz in (-0.08,-0.05,-0.02,0.0,0.03):
    band=[v for v,d in vv if abs(v.z-(hz+dz))<0.006]
    if band:
        bk=min(band,key=lambda v:v.dot(F)); print("corpo dz",dz,"tras",tuple(round(x,3) for x in comp("Right", bk-SH0["Right"])), "n",len(band))
print("objetos", [o.name for o in bpy.data.objects if o.type=='MESH'][:30])
print("acoes", [a.name for a in bpy.data.actions][-15:])
