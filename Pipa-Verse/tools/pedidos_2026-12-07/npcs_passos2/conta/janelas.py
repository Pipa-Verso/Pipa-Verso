# Janelas de fase (fracao do ciclo do andar_natural, 80 amostras) em que a troca fica <= 5 cm nos dois pes, nas escalas 0,70/0,79/0,85/1,0:
#  parar  = andar congelado na fase -> idle_peso (qualquer fade);  iniciar = idle_peso -> andar entrando na fase, fade 0,1 s, 0,15-0,8 m/s,
#  1 quadro de atraso das pernas (PersonagemMovel: deslocamento cru do quadro). Codigo: Personagem.FASE_INICIO_PASSO = 9/80, PARAR_* .
import importlib.util, sys, os
aqui = os.path.dirname(os.path.abspath(__file__))
an, idl = sys.argv[1], sys.argv[2]; sys.argv = ['x', an, idl]
spec = importlib.util.spec_from_file_location('tr', os.path.join(aqui, 'troca.py')); tr = importlib.util.module_from_spec(spec); spec.loader.exec_module(tr)
L = tr.rf.L; M = 80; tr.ATRASO_Q = 1
for nome, f in (('parar', lambda e, ph: max(tr.parar(e, ph, 0.3))),
                ('iniciar', lambda e, ph: max(max(tr.iniciar(e, V, ph, 0.1)) for V in (0.15, 0.3, 0.45, 0.6, 0.8)))):
    pior = []
    for i in range(M):
        ph = i*L/M
        pior.append(max(f(e, ph) for e in (0.70, 0.79, 0.85, 1.0)))
    ok = [i for i in range(M) if pior[i] <= 0.05]
    print(nome, 'fases ok (i/80):', ok)
    print('   pior arrasto nessas fases (cm):', ', '.join(f'{i}:{pior[i]*100:.1f}' for i in ok))
