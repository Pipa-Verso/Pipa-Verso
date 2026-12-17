import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import importar_pecas as ip, unity_mesh as um, formas_aprovado, digo_forma, corpo_jogo as CJ, foto, rosto_digo as RD
for m in (formas_aprovado, digo_forma, CJ, foto, RD): importlib.reload(m)
P = ip.ler_peca(ip.PECAS_DIR + "/AvatarBase_recmdZ4c4ENEO817.asset", True)
partes = [(um.ler_malha(p['malha']), p['ossos']) for p in P if p['malha']]
H = CJ.montar(partes, 'Male', 'Heavy', 'digo')
objs = sorted([o for o in bpy.data.collections['Digo_genies'].objects if o.type == 'MESH'], key=lambda o: int(o.name.split('_')[2]))
for o, v in zip(objs, H):
    v = np.asarray(v, dtype=np.float64); v = v + RD.aplicar(o.name, v)
    k = o.data.shape_keys.key_blocks.get('Digo') or o.shape_key_add(name='Digo', from_mix=False)
    k.data.foreach_set('co', np.asarray(v, dtype=np.float64).ravel())
    for kb in o.data.shape_keys.key_blocks: kb.value = 1.0 if kb.name == 'Digo' else 0.0
    if o.get('papel') == 'pele':
        nt = o.data.materials[0].node_tree
        for n in [n for n in nt.nodes if n.type == 'TEX_IMAGE']: nt.nodes.remove(n)
        nt.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.62, 0.36, 0.22, 1)
# medida de malha esticada (Digo x base)
for o in objs:
    kb = o.data.shape_keys.key_blocks; A = np.array([v.co[:] for v in kb['Digo'].data]); B = np.array([v.co[:] for v in kb['Base'].data])
    E = np.array([e.vertices[:] for e in o.data.edges]); q = np.linalg.norm(A[E[:,0]]-A[E[:,1]],axis=1)/np.maximum(np.linalg.norm(B[E[:,0]]-B[E[:,1]],axis=1),1e-6)
    print(o.name, 'estica', round(float(q.max()),2), 'encolhe', round(float(q.min()),2), 'zmin', round(float(A[:,2].min())*1000,1))
import sobrepor; importlib.reload(sobrepor)
import cabelo; importlib.reload(cabelo); cabelo.fazer()
for v in ('frente', 'lado2', '34'): sobrepor.par('s1_' + v, v)
bpy.ops.wm.save_mainfile()
