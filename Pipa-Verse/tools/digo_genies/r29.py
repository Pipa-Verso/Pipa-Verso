import bpy, numpy as np
def k(o, n='Digo'): return np.array([v.co[:] for v in o.data.shape_keys.key_blocks[n].data])
S = k(bpy.data.objects['Digo_genies_6_pele']); C = k(bpy.data.objects['Camiseta_Digo_M'])
a = bpy.data.objects['Esq_Digo_genies']
for b in a.data.bones:
    if any(s in b.name for s in ('LeftArm', 'LeftForeArm', 'LeftShoulder', 'Spine', 'Hips')) and 'Twist' not in b.name: print(b.name, np.round(a.matrix_world @ b.head_local, 3), np.round(a.matrix_world @ b.tail_local, 3))
print('camisa x', C[:, 0].min().round(3), C[:, 0].max().round(3), 'z', C[:, 2].min().round(3), C[:, 2].max().round(3))
m = C[:, 0] > 0.15; print('manga x>0.15 z', C[m, 2].min().round(3), C[m, 2].max().round(3), 'xmax', C[m, 0].max().round(3))
for z in (0.62, 0.66, 0.70, 0.75, 0.80, 0.85, 0.90, 0.95, 1.0):
    s = C[(abs(C[:, 2] - z) < 0.006) & (abs(C[:, 0]) < 0.2)]; b = S[(abs(S[:, 2] - z) < 0.006) & (abs(S[:, 0]) < 0.2)]
    if len(s): print(z, 'camisa x', s[:, 0].max().round(3), 'y', s[:, 1].min().round(3), s[:, 1].max().round(3), '| corpo x', b[:, 0].max().round(3) if len(b) else '-', 'y', (b[:, 1].min().round(3), b[:, 1].max().round(3)) if len(b) else '-')
