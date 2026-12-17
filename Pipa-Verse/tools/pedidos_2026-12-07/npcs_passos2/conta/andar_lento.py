# Andar lento (0,15-0,45 m/s) no andar_natural com o ritmo casado (ritmo = v / (0,88 x escala)): passos/s, passada e arrasto do pe
# plantado pelo criterio do medidor (pe a <= 2 cm da altura minima; deslocamento horizontal dentro do trecho). Usa ../../npcs_passos/conta.
# Tambem: o mesmo corpo com o ritmo ERRADO (pernas a 0,8 m/s = PASSEIO_VEL, como o max(vAgente, vReal) antigo). Uso: andar_lento.py <andar_natural.anim>
import sys, os
aqui = os.path.dirname(os.path.abspath(__file__)); base = os.path.join(aqui, '..', '..', 'npcs_passos', 'conta')
anim = sys.argv[1]
for esc in (0.79, 1.0):
    sys.argv = ['x', anim, str(esc)]
    src = open(os.path.join(base, 'arrasto_correr.py'), encoding='utf-8').read().split('print(f"clipe')[0]
    g = {'__file__': os.path.join(base, 'arrasto_correr.py')}; exec(src, g)
    nat = 0.88 * esc
    for V in (0.15, 0.17, 0.25, 0.35, 0.45):
        r = V / nat; a = g['arrasto'](r, V); rr = 0.8 / nat; b = g['arrasto'](rr, V)
        print(f"escala {esc}: corpo {V:.2f} m/s -> ritmo {r:.2f}, {1.5*r:.2f} passos/s, passada {V/(1.5*r):.2f} m, arrasto E {a['LeftFoot']*100:.1f} / D {a['RightFoot']*100:.1f} cm"
              f"   | pernas a 0,8 m/s (antigo): {1.5*rr:.2f} passos/s, arrasto E {b['LeftFoot']*100:.1f} / D {b['RightFoot']*100:.1f} cm")
