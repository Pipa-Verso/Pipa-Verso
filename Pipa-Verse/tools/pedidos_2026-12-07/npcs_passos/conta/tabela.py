# Tabela de arrasto (cm, pior pe) por v_natural assumida (escala 1) e escala do corpo, ritmo 1.
import importlib.util, sys, os
aqui = os.path.dirname(os.path.abspath(__file__))
anim = sys.argv[1]; vals = [float(x) for x in sys.argv[2].split(',')]
for esc in (0.70, 0.79, 0.85, 1.0):
    sys.argv = ['x', anim, str(esc)]
    spec = importlib.util.spec_from_file_location('a', os.path.join(aqui, 'arrasto_correr.py'))
    src = open(os.path.join(aqui, 'arrasto_correr.py'), encoding='utf-8').read().split('print(f"clipe')[0]
    g = {'__file__': os.path.join(aqui, 'arrasto_correr.py')}; exec(src, g)
    linha = []
    for vn in vals:
        a = g['arrasto'](1.0, vn * esc); linha.append(f"{vn:.2f}: E {a['LeftFoot']*100:4.1f} D {a['RightFoot']*100:4.1f}")
    print(f"esc {esc}: " + " | ".join(linha))
