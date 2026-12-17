import bpy, numpy as np, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/corpos")
import foto, importlib; importlib.reload(foto)
dg = bpy.context.evaluated_depsgraph_get()
for novo, antes in (('Menino_novo','Menino_antes'),):
  for p in ('6_pele','8_roupa'):
    o=bpy.data.objects[novo+'_'+p]; a=bpy.data.objects[antes+'_'+p]
    ev=o.evaluated_get(dg).to_mesh(); A=np.array([v.co[:] for v in ev.vertices]); o.evaluated_get(dg).to_mesh_clear()
    ea=a.evaluated_get(dg).to_mesh(); B=np.array([v.co[:] for v in ea.vertices]); a.evaluated_get(dg).to_mesh_clear()
    R=np.array([v.co[:] for v in o.data.vertices])
    E=np.array([e.vertices[:] for e in o.data.edges]); q=np.linalg.norm(A[E[:,0]]-A[E[:,1]],axis=1)/np.maximum(np.linalg.norm(B[E[:,0]]-B[E[:,1]],axis=1),1e-6)
    for i in np.argsort(q)[:5]: print(p,'enc',round(q[i],2),R[E[i,0]].round(3))
    for i in np.argsort(q)[-5:]: print(p,'est',round(q[i],2),R[E[i,0]].round(3))
x=bpy.data.objects['Esq_Menino_novo'].location.x
foto.ver('m2_ombro', ['Menino_novo','Esqueleto_Esq_Menino_novo'], '34', perto=((x+0.15,0,1.08),0.45))
foto.ver('m2_ombro_f', ['Menino_novo','Esqueleto_Esq_Menino_novo'], 'frente', perto=((x+0.15,0,1.08),0.45))
