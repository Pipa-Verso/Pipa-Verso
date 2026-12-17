"""Item 04 (02/12): para cada MeshRenderer da cena que usa o material alvo (guid), conta os triângulos da submalha
desse slot na malha .asset (leitura em texto, sem Unity). Uso: python azul_submalhas.py <cena> <guid> <saida>"""
import re, sys, os, glob
sys.path.insert(0, r'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo')
sys.stdout.reconfigure(encoding='utf-8')
from cena_chao import ler_malha
cena, saida = sys.argv[1], sys.argv[3]
alvos = set(sys.argv[2].split(','))
raiz = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets'
# guid -> caminho (só .asset de malha, para não varrer tudo)
g2p = {}
for meta in glob.glob(raiz + '/**/*.asset.meta', recursive=True):
    with open(meta, encoding='utf-8', errors='replace') as f:
        for l in f:
            if l.startswith('guid:'):
                g2p[l.split()[1]] = meta[:-5]; break
re_head = re.compile(r'^--- !u!(\d+) &(-?\d+)')
nome = {}; mr = {}; mf = {}; ativo = {}; tr = {}
t = cid = None; inm = False
for line in open(cena, encoding='utf-8', errors='replace'):
    m = re_head.match(line)
    if m:
        t = int(m.group(1)); cid = m.group(2); inm = False
        if t == 23: mr[cid] = {'mats': []}
        elif t == 33: mf[cid] = {}
        elif t == 4: tr[cid] = {}
        continue
    s = line.strip()
    if t == 1:
        if s.startswith('m_Name:'): nome[cid] = s[7:].strip()
        elif s.startswith('m_IsActive:'): ativo[cid] = s.endswith('1')
    elif t in (23, 33, 4):
        d = mr[cid] if t == 23 else (mf[cid] if t == 33 else tr[cid])
        if s.startswith('m_GameObject:'): d['go'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif t == 4 and s.startswith('m_Father:'): d['pai'] = re.search(r'fileID: (-?\d+)', s).group(1)
        elif t == 33 and s.startswith('m_Mesh:'):
            fm = re.search(r'fileID: (-?\d+)(?:, guid: (\w+))?', s); d['mesh'] = (fm.group(1), fm.group(2))
        elif t == 23:
            if s.startswith('m_Materials:'): inm = True
            elif inm and s.startswith('- {fileID'):
                g = re.search(r'guid: (\w+)', s); d['mats'].append(g.group(1) if g else '0')
            elif inm: inm = False
            if s.startswith('m_Enabled:'): d['hab'] = s.endswith('1')
tr_go = {d['go']: k for k, d in tr.items() if 'go' in d}
mf_go = {d['go']: d for d in mf.values() if 'go' in d}
def caminho_ativo(go):
    ns = []; at = True; tid = tr_go.get(go)
    while tid and tid in tr:
        g = tr[tid].get('go'); ns.append(nome.get(g, '?')); at = at and ativo.get(g, True); tid = tr[tid].get('pai')
    return '/'.join(reversed(ns)), at
out = open(saida, 'w', encoding='utf-8')
for rid, d in mr.items():
    if not alvos & set(d['mats']): continue
    go = d['go']; cam, at = caminho_ativo(go); mesh = mf_go.get(go, {}).get('mesh')
    p = g2p.get(mesh[1]) if mesh else None
    for slot, g in enumerate(d['mats']):
        if g not in alvos: continue
        ntri = '?'
        if p:
            r = ler_malha(p, mesh[0])
            if r and slot < len(r[2]):
                tris = r[2][slot]; ntri = len(tris)
                if ntri:
                    v = r[1][tris.reshape(-1)]
                    ntri = '%d tri  bbox local x %.1f..%.1f z %.1f..%.1f y %.2f..%.2f' % (ntri, v[:,0].min(), v[:,0].max(), v[:,2].min(), v[:,2].max(), v[:,1].min(), v[:,1].max())
        out.write(g[:8] + ' %s | ativo=%s hab=%s | slot %d | malha %s | %s\n' % (cam, at, d.get('hab'), slot, os.path.basename(p) if p else mesh, ntri))
out.close()
