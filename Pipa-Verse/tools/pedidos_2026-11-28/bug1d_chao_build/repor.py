"""bug1d (28/11): repõe na CÓPIA as malhas de colisão EXATAS no lugar das decimadas pela WebCirurgia.

Para cada WebGerado/ColisorSo/*_col.asset que veio (via WebGerado/Cirurgia) de uma malha de Otimizado/ColisaoO12A/O12J
(plano_repor.json), troca o CONTEÚDO do .asset pelo da malha original do PROJETO, mantendo o .meta (guid) e o fileID 4300000
que as cenas usam. Malha que estava em partes (_p0/_p1/_p2, três MeshCollider no mesmo objeto): cada parte recebe um terço
contíguo dos triângulos originais (mesmo vértice, índice de 32 bits) — juntas, todos os triângulos, nenhum repetido.
Antes guarda as da cópia em antes_copia/ (desfazer: python repor.py desfazer).
"""
import json, os, re, sys, shutil

AQUI = os.path.dirname(os.path.abspath(__file__))
W = 'D:/Pipa Verse/PipaVerse-Web/Assets/'
P = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/'
ANTES = os.path.join(AQUI, 'antes_copia')


def tri(s):
    return sum(int(x) for x in re.findall(r'indexCount: (\d+)', s)) // 3


def parte(s, i, n):
    subs = re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: (\d+)\s+baseVertex: (\d+)', s)
    assert len(subs) == 1 and subs[0][0] == '0' and subs[0][3] == '0', 'partes só com 1 submalha'
    assert re.search(r'm_IndexFormat: (\d)', s).group(1) == '1', 'esperado índice de 32 bits'
    ib = re.search(r'm_IndexBuffer: ([0-9a-f]*)', s).group(1)
    ntri = len(ib) // 24                      # 3 índices × 4 bytes × 2 hex
    a, b = ntri * i // n, ntri * (i + 1) // n
    novo = ib[a * 24:b * 24]
    s = s.replace('m_IndexBuffer: ' + ib, 'm_IndexBuffer: ' + novo, 1)
    s = re.sub(r'(firstByte: 0\s+indexCount: )\d+', lambda m: m.group(1) + str((b - a) * 3), s, count=1)
    return s


def main():
    pl = json.load(open(os.path.join(AQUI, 'plano_repor.json')))
    if len(sys.argv) > 1 and sys.argv[1] == 'desfazer':
        for p in pl:
            shutil.copy2(os.path.join(ANTES, p['col']), W + 'WebGerado/ColisorSo/' + p['col'])
        print('desfeito:', len(pl)); return
    os.makedirs(ANTES, exist_ok=True)
    grupos = {}
    for p in pl:
        grupos.setdefault(p['src'], []).append(p)
    for src, ps in grupos.items():
        orig = open(P + src, encoding='utf-8').read()
        assert re.findall(r'--- !u!43 &(-?\d+)', orig) == ['4300000'], src
        ps = sorted(ps, key=lambda q: q['col'])
        for i, p in enumerate(ps):
            dest = W + 'WebGerado/ColisorSo/' + p['col']
            velho = open(dest, encoding='utf-8').read()
            assert re.findall(r'--- !u!43 &(-?\d+)', velho) == ['4300000'], dest
            if not os.path.exists(os.path.join(ANTES, p['col'])):
                shutil.copy2(dest, os.path.join(ANTES, p['col']))
            s = parte(orig, i, len(ps)) if len(ps) > 1 else orig
            nome = p['col'][:-len('.asset')]
            s = re.sub(r'(\n  m_Name: ).*', lambda m: m.group(1) + nome, s, count=1)
            open(dest, 'w', encoding='utf-8', newline='\n').write(s)
            print('%-50s %7d -> %7d tri  (%s%s)' % (p['col'], tri(velho), tri(s), src.split('/')[-2],
                                                    ' parte %d/%d' % (i + 1, len(ps)) if len(ps) > 1 else ''))
        if len(ps) > 1:
            print('   soma das partes = %d (original %d)' % (sum(tri(open(W + 'WebGerado/ColisorSo/' + q['col'], encoding='utf-8').read()) for q in ps), tri(orig)))


if __name__ == '__main__':
    main()
