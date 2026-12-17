import bpy, numpy as np
def malha(o):
    dg = bpy.context.evaluated_depsgraph_get(); m = o.evaluated_get(dg).to_mesh()
    P = np.array([(o.matrix_world @ v.co)[:] for v in m.vertices]); o.evaluated_get(dg).to_mesh_clear(); return P
def raio(P, a, b):
    e = b - a; L = np.linalg.norm(e); e /= L
    k = (P - a) @ e; s = (k > L * 0.35) & (k < L * 0.65)
    d = np.linalg.norm((P - a) - np.outer(k, e), axis=1)[s]
    d = d[d < 0.15]
    return (float(np.median(d)), float(np.percentile(d, 90))) if len(d) else (0, 0)
arms = [o for o in bpy.data.objects if o.type == 'ARMATURE']
print([a.name for a in arms])
ref = [a for a in arms if a.name.startswith('Esq_') is False][0]
print('ref bones', [b.name for b in ref.data.bones][:60])
from mathutils import Vector
def cab(a, n): return np.array((a.matrix_world @ a.pose.bones[n].head)[:])
R = malha(bpy.data.objects['Digo_novo_malha'])
G = np.vstack([malha(o) for o in bpy.data.collections['Digo_genies'].objects if o.type == 'MESH'])
alt_r = R[:, 2].max() - R[:, 2].min(); alt_g = G[:, 2].max() - G[:, 2].min()
print(f'altura ref {alt_r:.3f} genies {alt_g:.3f}')
g = bpy.data.objects['Esq_Digo_genies']
segs = {'braço': (('LeftArm', 'LeftForeArm'), ('LeftArmTwist1Bind', 'LeftForeArmTwist1Bind')),
        'antebraço': (('LeftForeArm', 'LeftHand'), ('LeftForeArmTwist1Bind', 'LeftHandBind')),
        'coxa': (('LeftUpLeg', 'LeftLeg'), ('LeftUpLegTwist1Bind', 'LeftLegTwist1Bind')),
        'canela': (('LeftLeg', 'LeftFoot'), ('LeftLegTwist1Bind', 'LeftFootBind'))}
for k, ((a1, b1), (a2, b2)) in segs.items():
    rr = raio(R, cab(ref, a1), cab(ref, b1)); rg = raio(G, cab(g, a2), cab(g, b2))
    Lr = np.linalg.norm(cab(ref, b1) - cab(ref, a1)); Lg = np.linalg.norm(cab(g, b2) - cab(g, a2))
    print(f'{k}: ref raio {rr[0]*100:.1f}cm (comp {Lr*100:.0f}) | genies {rg[0]*100:.1f}cm (comp {Lg*100:.0f}) | razão raio/altura ref {rr[0]/alt_r:.4f} gen {rg[0]/alt_g:.4f}')
def mao(a, pre, P):
    w = np.linalg.norm(cab(a, pre + 'Index1' + ('Bind' if a == g else '')) - cab(a, pre + 'Pinky1' + ('Bind' if a == g else '')))
    c = cab(a, pre + 'Middle1' + ('Bind' if a == g else '')); h = cab(a, 'LeftHand' + ('Bind' if a == g else ''))
    pts = P[np.linalg.norm(P - (c + h) / 2, axis=1) < 0.035]
    esp = np.ptp(pts @ np.cross(c - h, cab(a, pre + 'Index1' + ('Bind' if a == g else '')) - h) / np.linalg.norm(np.cross(c - h, cab(a, pre + 'Index1' + ('Bind' if a == g else '')) - h))) if len(pts) else 0
    comp = np.linalg.norm(cab(a, pre + 'Middle3' + ('Bind' if a == g else '')) - h)
    return w, esp, comp
for nome, a, P, alt in (('ref', ref, R, alt_r), ('genies', g, G, alt_g)):
    w, e, c = mao(a, 'LeftHand', P)
    print(f'mão {nome}: largura nós {w*100:.1f} cm, espessura palma {e*100:.1f} cm, punho→ponta média {c*100:.1f} cm | /altura {w/alt:.4f} {e/alt:.4f} {c/alt:.4f}')
for z in (0.45, 0.55, 0.65):
    for nome, P, alt, xc in (('ref', R, alt_r, 0.8), ('gen', G, alt_g, 0.0)):
        zz = R[:, 2].min() + z * alt if nome == 'ref' else z * alt
        s = P[(np.abs(P[:, 2] - zz) < 0.006) & (np.abs(P[:, 0] - xc) < 0.25)]
        print(f'  tronco {z:.2f}·altura {nome}: larg {np.ptp(s[:,0])/alt:.3f} prof {np.ptp(s[:,1])/alt:.3f}')
