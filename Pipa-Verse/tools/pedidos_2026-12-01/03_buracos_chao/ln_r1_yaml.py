"""ITEM 03 (02/12): ruas LN_R1 — o MeshCollider do pai (LN_R1_Qx_y) passa a usar a malha do desenho do filho LN_R1_Qx_y_LOD0
(colisão de chão = malha do visual, lei 02/12), por edição de TEXTO da ReeloCity.unity (Unity fechado). Só troca a linha m_Mesh do
MeshCollider; só aplica se o filho _LOD0 tem transform identidade (posição 0, rotação identidade, escala 1) em relação ao pai.
Uso: python ln_r1_yaml.py <cena> [aplicar]"""
import re, sys
cena = sys.argv[1]; aplicar = len(sys.argv) > 2 and sys.argv[2] == 'aplicar'
txt = open(cena, encoding='utf-8', newline='').read()
partes = re.split(r'(?m)^(?=--- !u!)', txt)
docs = {}
for i, p in enumerate(partes):
    m = re.match(r'--- !u!(\d+) &(-?\d+)', p)
    if m: docs[m.group(2)] = (int(m.group(1)), i)
def campo(p, nome):
    m = re.search(r'(?m)^  ' + nome + r': (.*)$', p); return m.group(1) if m else None
nomes = {}
for k, (t, i) in docs.items():
    if t == 1:
        n = campo(partes[i], 'm_Name')
        if n and re.fullmatch(r'LN_R1_Q-?\d+_-?\d+(_LOD0)?', n): nomes.setdefault(n, []).append(k)
comp = lambda go, tipo: [c for c in re.findall(r'component: \{fileID: (-?\d+)\}', partes[docs[go][1]]) if c in docs and docs[c][0] == tipo]
feitos, pulados = [], []
for n, gos in sorted(nomes.items()):
    if n.endswith('_LOD0') or len(gos) != 1: continue
    pai = gos[0]; mcs = comp(pai, 64)
    if not mcs: continue
    filho = (nomes.get(n + '_LOD0') or [None])[0]
    if filho is None: pulados.append((n, 'sem _LOD0')); continue
    tf = comp(filho, 4)[0]; pt = partes[docs[tf][1]]
    ident = '{x: 0, y: 0, z: 0}' in campo(pt, 'm_LocalPosition') and campo(pt, 'm_LocalRotation').startswith('{x: 0, y: 0, z: 0, w: 1}') and '{x: 1, y: 1, z: 1}' in campo(pt, 'm_LocalScale')
    tpai = comp(pai, 4)[0]
    if campo(pt, 'm_Father') != '{fileID: ' + tpai + '}': pulados.append((n, '_LOD0 não é filho direto')); continue
    if not ident: pulados.append((n, 'transform do _LOD0 não é identidade: ' + campo(pt, 'm_LocalPosition'))); continue
    mf = comp(filho, 33)[0]; malha = campo(partes[docs[mf][1]], 'm_Mesh')
    i = docs[mcs[0]][1]; antes = campo(partes[i], 'm_Mesh')
    partes[i] = re.sub(r'(?m)^  m_Mesh: .*$', '  m_Mesh: ' + malha, partes[i], count=1)
    feitos.append((n, antes, malha))
for f in feitos: print('TROCA', *f)
for p in pulados: print('PULA', *p)
print('trocas', len(feitos), 'puladas', len(pulados))
if aplicar and feitos:
    open(cena, 'w', encoding='utf-8', newline='').write(''.join(partes)); print('GRAVADO')
