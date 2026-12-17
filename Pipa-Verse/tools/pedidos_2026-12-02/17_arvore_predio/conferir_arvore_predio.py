# Item 17 (02/12) — CONFERÊNCIA contra regressão (só leitura do disco): REPROVA se alguma árvore da FlorestaReelo (arvores.bytes)
# voltar para dentro de prédio (tronco dentro da caixa do BoxCollider, ou copa entrando >= 1,0 m nos dois eixos horizontais).
# Também REPROVA árvore NOMEADA da cena (ligada) com copa entrando >= 1,0 m nos dois eixos horizontais em prédio ligado (copa.py).
# uso: python conferir_arvore_predio.py   (relê a ReeloCity.unity do disco: ~20 s)
import subprocess, sys, json, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
subprocess.run([sys.executable, 'cena_disco.py', 'cena_hoje.pkl'], check=True)
subprocess.run([sys.executable, 'floresta_x.py'], check=True, stdout=subprocess.DEVNULL)
L = json.load(open('floresta_x_predios.json', encoding='utf-8'))
ruins = [r for r in L if r['tronco_dentro'] or min(r['entra_m'][0], r['entra_m'][2]) >= 1.0]
subprocess.run([sys.executable, 'copa.py'], check=True, stdout=subprocess.DEVNULL)
C = json.load(open('copas_x_predios.json', encoding='utf-8'))
ruinsC = [r for r in C if r['ativa'] and r['predio_ativo'] and min(r['entra_m'][0], r['entra_m'][2]) >= 1.0]
for r in ruinsC: print('REPROVADO: árvore da cena %s com a copa %s m dentro de %s' % (r['arvore'], r['entra_m'], r['predio']))
print('OK: nenhuma árvore nomeada ligada com copa >= 1 m dentro de prédio (%d encostam < 1 m ou estão desligadas)' % len(C) if not ruinsC else 'REPROVADO (cena): %d' % len(ruinsC))
for r in ruins: print('REPROVADO: árvore da floresta modelo %d #%d em %s dentro de %s' % (r['modelo'], r['indice'], r['pos'], r['caixa']))
print('OK: nenhuma árvore da floresta dentro de prédio (%d só encostam a ponta da copa, < 1 m)' % len(L) if not ruins else 'REPROVADO: %d' % len(ruins))
sys.exit(1 if ruins or ruinsC else 0)
