# corpo do Digo (Genies, Forte, menos barriga) — sem os ajustes do rosto (a cabeça vai ser a do Digo de referência)
import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import importar_pecas as ip, unity_mesh as um, formas_aprovado, digo_forma, corpo_jogo as CJ
for m in (formas_aprovado, digo_forma, CJ): importlib.reload(m)
P = ip.ler_peca(ip.PECAS_DIR + "/AvatarBase_recmdZ4c4ENEO817.asset", True)
partes = [(um.ler_malha(p['malha']), p['ossos']) for p in P if p['malha']]
H = CJ.montar(partes, 'Male', 'Heavy', 'digo')
objs = sorted([o for o in bpy.data.collections['Digo_genies'].objects if o.type == 'MESH'], key=lambda o: int(o.name.split('_')[2]))
for o, v in zip(objs, H):
    k = o.data.shape_keys.key_blocks['Digo']; k.data.foreach_set('co', np.asarray(v, dtype=np.float64).ravel())
    kb = o.data.shape_keys.key_blocks; A = np.asarray(v); B = np.array([x.co[:] for x in kb['Base'].data])
    E = np.array([e.vertices[:] for e in o.data.edges]); q = np.linalg.norm(A[E[:,0]]-A[E[:,1]],axis=1)/np.maximum(np.linalg.norm(B[E[:,0]]-B[E[:,1]],axis=1),1e-6)
    if o.name.endswith(('6_pele', '7_roupa', '8_roupa')): print(o.name, 'estica', round(float(q.max()), 2), 'encolhe', round(float(q.min()), 2))
# o cabelo/sobrancelha/olhos feitos à mão saem (a cabeça nova traz os dela)
for ob in list(bpy.data.collections['Digo_cabelo'].objects): bpy.data.objects.remove(ob, do_unlink=True)
bpy.ops.wm.save_mainfile()
