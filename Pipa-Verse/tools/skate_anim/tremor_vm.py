# 18/10/2026 — Tremor no que toca: aceleração (2ª diferença) por quadro do quadril, joelhos, tornozelos, mãos e cabeça (mundo) e do
# centro do shape; pico > 3× a mediana da própria ação e > 1,5 cm/quadro² = tranco. Só lê.
import bpy, statistics
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene; P = G.pose.bones
OS = ['Hips', 'LeftLeg', 'RightLeg', 'LeftFoot', 'RightFoot', 'LeftHand', 'RightHand', 'Head']
for nome in globals().get('TREM') or sorted(a.name for a in bpy.data.actions if a.name.startswith('vm_') and not a.name.endswith('_skate')):
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions.get(nome + '_skate'); N = int(a.frame_range[1]) + 1
    pos = {o: [] for o in OS + ['shape']}
    for f in range(N):
        sc.frame_set(f); bpy.context.view_layer.update()
        for o in OS: pos[o].append((G.matrix_world @ P[o].head).copy())
        pos['shape'].append(SK.matrix_world.translation.copy())
    livre = range(a['livre'][0] - 1, a['livre'][1] + 2) if 'livre' in a else range(0)
    ruim = []
    for o, ps in pos.items():
        ac = [(ps[f + 1] - 2 * ps[f] + ps[f - 1]).length for f in range(1, N - 1)]
        med = statistics.median(ac) if ac else 0
        for f, v in enumerate(ac, 1):
            if v > max(0.015, 3 * med) and not (o == 'shape' and f in livre) and not (o == 'shape' and N < 30): ruim.append((o, f, round(v * 100, 1)))
    ruim.sort(key=lambda x: -x[2]); print(f"TREMOR {'OK ' if not ruim else 'RUIM'} {nome}: pior {ruim[:4]}")
