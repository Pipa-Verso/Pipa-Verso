# diagnóstico: o boné dobra/estica perto do logo? compara cada triângulo final (Digo) com o do catálogo escalado
import bpy, numpy as np, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import bone_digo as BD; importlib.reload(BD)
for b in ('Bone_N1_Digo_M', 'Bone_N3_Digo_M'):
    o = bpy.data.objects[b]; me = o.data; me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    kb = me.shape_keys.key_blocks
    print(b, [k.name for k in kb])
    import conjuntos as CJ
    with bpy.data.libraries.load(CJ.ARQ) as (a_, b_): b_.objects = [b]
    src = b_.objects[0]; A = np.array([v.co[:] for v in src.data.vertices]); bpy.data.objects.remove(src)
    dg = bpy.context.evaluated_depsgraph_get(); oe = o.evaluated_get(dg); m2 = oe.to_mesh(); F = np.array([o.matrix_world @ v.co for v in m2.vertices]); oe.to_mesh_clear()
    def nrm(P): n = np.cross(P[T[:,1]]-P[T[:,0]], P[T[:,2]]-P[T[:,0]]); return n
    na, nf = nrm(A), nrm(F)
    ra0 = np.linalg.norm(nf,axis=1)/np.maximum(np.linalg.norm(na,axis=1),1e-12)
    ra = ra0/np.median(ra0)
    cosv = (na*nf).sum(1)/np.maximum(np.linalg.norm(na,axis=1)*np.linalg.norm(nf,axis=1),1e-12)
    c = F[T].mean(1)
    frente = (c[:,1] < np.percentile(c[:,1], 30)) & (c[:,2] > 1.40)
    print(' virados', int((cosv<0).sum()), ' frente virados', int((cosv[frente]<0.3).sum()), ' area min/max frente', np.round(ra[frente].min(),2), np.round(ra[frente].max(),2))
    for i in np.where(frente & ((cosv<0.5)|(ra<0.4)|(ra>2.5)))[0][:15]: print('  tri', i, np.round(c[i],3), 'cos', round(float(cosv[i]),2), 'area', round(float(ra[i]),2))
