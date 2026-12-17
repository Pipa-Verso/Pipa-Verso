import sys, types, json, numpy as np
for n in ('bpy', 'mathutils'):
    m = types.ModuleType(n); m.Vector = object; m.Matrix = object; sys.modules[n] = m
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas"); sys.path.insert(0, '.')
import importar_pecas as ip, unity_mesh as um, corpo_jogo as CJ
P = ip.ler_peca(ip.PECAS_DIR + "/AvatarBase_recmdZ4c4ENEO817.asset", True)
partes = [(um.ler_malha(p['malha']), p['ossos']) for p in P if p['malha']]
esq, W = CJ.ligacao(partes)
J = {n: CJ.u2b(M[:3, 3]).tolist() for n, M in W.items()}
json.dump(J, open('juntas_genies.json', 'w'), indent=0)
for n in ['Hips','LeftUpLeg','LeftLeg','LeftFoot','LeftToeBase','Spine','Spine1','Spine2','Neck','LeftShoulder','LeftArm','LeftForeArm','LeftHand','LeftHandMiddle1','LeftHandMiddle3','Jaw','LeftEye','RightEye']:
    if n in J: print(n, np.round(J[n], 3))
