import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
L = io.open('gerar_pistas_vento.py', encoding='utf-8').read().split('\n')
for i, l in enumerate(L):
    if l.startswith('VARAL_DIR = '):
        L[i] = 'VARAL_DIR = os.path.join(os.path.dirname(SAIDA), "..", "Varal")   # cenarios/Varal'
        print('linha', i + 1, 'trocada')
io.open('gerar_pistas_vento.py', 'w', encoding='utf-8').write('\n'.join(L))
