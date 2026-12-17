"""Item 04 (02/12): SÓ LEITURA. Censo do material azul Rua_Calcada_Centro (guid 77d321d7…) NO QUE O JOGO CARREGA:
núcleo Gerado/Cidade/ReeloCity.unity + todas as cenas de setor. Para cada renderer que tem esse material num slot, conta os
triângulos da submalha desse slot na malha (.asset em Gerado/PisosCelula, MalhasSetor ou Recortes).
Uso: python censo_azul_jogo.py <saida.tsv>"""
import re, sys, glob, os, collections
U = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/'
AZUL = '77d321d7ff00ad4468ced77e2c5bc7ea'
g2p = {}
for pasta in ('PipaVerse/Gerado', 'PipaVerse/Cenario/ReeloCity', 'PipaVerse/Environment/Shops/Shared'):
    for meta in glob.glob(U + pasta + '/**/*.asset.meta', recursive=True):
        with open(meta, encoding='utf-8', errors='replace') as f:
            for l in f:
                if l.startswith('guid:'): g2p[l.split()[1]] = meta[:-5]; break
cache = {}
def subs(p, fid):
    k = (p, fid)
    if k not in cache:
        d = open(p, encoding='utf-8', errors='replace').read()
        partes = re.split(r'\n(?=--- !u!)', d); blk = None
        for q in partes:
            m = re.match(r'--- !u!43 &(-?\d+)', q)
            if m and (m.group(1) == fid or sum(1 for z in partes if z.startswith('--- !u!43')) == 1): blk = q; break
        cache[k] = [int(b) // 3 for a, b in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)', blk)] if blk else None
    return cache[k]
out = open(sys.argv[1], 'w', encoding='utf-8'); tot = collections.Counter(); por = collections.Counter()
cenas = [U + 'PipaVerse/Gerado/Cidade/ReeloCity.unity'] + sorted(glob.glob(U + 'PipaVerse/Gerado/Cidade/Setores/*.unity'))
for c in cenas:
    t = open(c, encoding='utf-8', errors='replace').read()
    if AZUL not in t: continue
    nomes = {m.group(1): m.group(2) for m in re.finditer(r'--- !u!1 &(\d+)\nGameObject:\n(?:.*\n)*?  m_Name: (.*)', t)}
    malhas = {}
    for m in re.finditer(r'--- !u!33 &\d+\nMeshFilter:\n(?:.*\n)*?  m_GameObject: \{fileID: (\d+)\}\n  m_Mesh: \{fileID: (-?\d+), guid: (\w+)', t): malhas[m.group(1)] = (m.group(2), m.group(3))
    for m in re.finditer(r'--- !u!23 &\d+\nMeshRenderer:\n((?:.*\n)*?)(?=--- )', t):
        blk = m.group(1)
        if AZUL not in blk: continue
        go = re.search(r'm_GameObject: \{fileID: (\d+)\}', blk).group(1)
        mats = re.findall(r'- \{fileID: \d+(?:, guid: (\w+))?', blk.split('m_Materials:')[1].split('m_StaticBatchInfo')[0])
        ms = malhas.get(go); p = g2p.get(ms[1]) if ms else None
        sb = subs(p, ms[0]) if p else None
        for i, g in enumerate(mats):
            if g != AZUL: continue
            n = sb[i] if sb and i < len(sb) else -1
            if n: out.write('%s\t%s\tslot %d\t%d tri\t%s\n' % (os.path.basename(c), nomes.get(go, '?'), i, n, os.path.basename(p) if p else ms))
            if n > 0: tot[re.sub(r'_c_.*|_\d+_\d+.*', '', nomes.get(go, '?'))] += n; por[os.path.basename(c)] += n
out.write('TOTAL por objeto: %s\n' % dict(tot)); out.close()
print('triângulos azuis no jogo, por objeto-fonte:', dict(tot)); print('cenas com azul:', len(por))
