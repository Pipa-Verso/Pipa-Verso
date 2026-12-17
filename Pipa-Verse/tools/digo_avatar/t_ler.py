import sys, importlib, time
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import unity_mesh as um; importlib.reload(um)
import numpy as np
t=time.time()
P = um.ler_peca(um.RAIZ + "/Resources/AvatarProprio/Pecas/AvatarBase_recmDqoKYpEG1TQV.asset")
for p in P:
    m = um.ler_malha(p['malha'])
    pos = m['pos']
    print(p['papel'], m['nome'], 'v', len(pos), 't', len(m['tris']), 'sub', m['submalhas'], 'ossos', len(p['ossos']), 'bp', len(m['bindposes']), 'bs', len(m['blendshapes']),
      'idxmax', int(m['osso'].max()) if 'osso' in m else None, 'pesosoma', round(float(m['peso'].sum(1).mean()),3) if 'peso' in m else None,
      'y', round(pos[:,1].min(),3), round(pos[:,1].max(),3), 'uv', m['uv0'].shape if 'uv0' in m else None)
    if m['blendshapes']: print('   ', [b[0] for b in m['blendshapes']][:90])
print(time.time()-t)
