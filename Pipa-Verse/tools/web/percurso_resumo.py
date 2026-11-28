# percurso_resumo.py PASTA rótulo1 rótulo2 ... — resume os percurso.txt (04/11/2026, plano de otimização)
import sys, os
def num(s):
    try: return float(s.strip().replace(',', '.'))
    except: return 0.0
E = sys.argv[1]
for c in sys.argv[2:]:
    L = [l.rstrip('\n').split(' | ') for l in open(os.path.join(E, c + '_percurso.txt'), encoding='utf-8') if ' | ' in l and not l.startswith('trecho')]
    L = [l for l in L if len(l) >= 11]
    anda = [l for l in L if (' ida ' in l[0] or ' volta ' in l[0])]
    fps = sum(num(l[2]) for l in anda) / max(1, len(anda))
    p95 = sorted(num(l[3].split('/')[1]) for l in anda)
    picos = sum(int(num(l[4].split('/')[0])) for l in anda); p100 = sum(int(num(l[4].split('/')[1])) for l in anda)
    at = [l for l in L if l[0].startswith('ativação')]
    ram = max(num(l[7].split('/')[-1]) for l in L)
    cpu = sum(num(l[5]) for l in anda) / max(1, len(anda)); gpu = sum(num(l[6]) for l in anda) / max(1, len(anda))
    pior = max(anda, key=lambda l: num(l[3].split('/')[1]))
    print(f"{c}: andando {fps:.0f} fps médio, p95 mediana {p95[len(p95)//2]:.0f} ms (pior {p95[-1]:.0f} ms em '{pior[0]}'), picos >50 ms {picos}, >100 ms {p100}, CPU {cpu:.0f} ms, GPU {gpu:.0f} ms | "
          f"ativação {at[0][-1].strip() if at else '-'} (maior quadro {at[0][3].split('/')[-1] if at else '-'} ms) | RAM pico {ram:.0f} MB | texturas {L[-1][9]} MB")
