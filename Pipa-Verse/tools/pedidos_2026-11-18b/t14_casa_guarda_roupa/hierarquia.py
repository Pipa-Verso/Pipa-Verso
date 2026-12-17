# Lista a hierarquia de Interiores/Interior_* numa cena .unity (YAML) — fonte (inteira) x núcleo (dividido).
import re, sys, json
def ler(caminho):
    go_nome = {}; tr_go = {}; tr_pai = {}; go_tr = {}; comp = {}
    cur = None; tipo = None
    with open(caminho, encoding='utf-8', errors='replace') as f:
        for linha in f:
            if linha.startswith('--- !u!'):
                m = re.match(r'--- !u!(\d+) &(-?\d+)', linha); tipo = int(m.group(1)); cur = m.group(2); continue
            if tipo == 1:
                if linha.startswith('  m_Name:'): go_nome[cur] = linha[9:].strip()
                elif linha.startswith('  - component: {fileID:'):
                    comp.setdefault(cur, []).append(re.search(r'fileID: (-?\d+)', linha).group(1))
            elif tipo in (4, 224):
                if linha.startswith('  m_GameObject: {fileID:'):
                    g = re.search(r'fileID: (-?\d+)', linha).group(1); tr_go[cur] = g; go_tr[g] = cur
                elif linha.startswith('  m_Father: {fileID:'):
                    tr_pai[cur] = re.search(r'fileID: (-?\d+)', linha).group(1)
    return go_nome, tr_go, tr_pai, go_tr
def caminho(t, go_nome, tr_go, tr_pai):
    p = []
    while t and t != '0' and t in tr_go:
        p.append(go_nome.get(tr_go[t], '?')); t = tr_pai.get(t)
    return '/'.join(reversed(p))
cena = sys.argv[1]; saida = sys.argv[2]
go_nome, tr_go, tr_pai, go_tr = ler(cena)
res = []
for t in tr_go:
    c = caminho(t, go_nome, tr_go, tr_pai)
    if c.startswith('Interiores/'): res.append(c)
res.sort()
open(saida, 'w', encoding='utf-8').write('\n'.join(res))
print(len(res), 'caminhos sob Interiores')
