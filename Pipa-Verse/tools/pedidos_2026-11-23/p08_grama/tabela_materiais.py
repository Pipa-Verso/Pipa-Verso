"""P08 — tabela de TODOS os materiais de grama/terra/chão usados na cena fonte, no núcleo e nas cenas de setor:
shader (névoa por vértice ou por pixel), texturas com import (sRGB, mip, streaming, tamanho máx.), slots e veredito.
Uso: python tabela_materiais.py <guid.json>"""
import sys, os, re, json, glob, collections
g = json.load(open(sys.argv[1]))
CENAS = ['Assets/PipaVerse/Cenas/ReeloCity.unity', 'Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity'] + glob.glob('Assets/PipaVerse/Gerado/Cidade/Setores/*.unity')
uso = collections.Counter()
rx = re.compile(r'\{fileID: 2100000, guid: (\w+)')
for c in CENAS:
    with open(c, encoding='utf-8', errors='ignore') as f:
        for l in f:
            if '2100000' in l:
                for m in rx.findall(l): uso[m] += 1
PAD = re.compile(r'gram|grass|terra|terreno|chao|ch[ãa]o|campo|campao|capim|baldio|soil|dirt|ground|ln_piso|canteiro|g1_|piso_intertravado|gramado', re.I)
# shaders próprios com névoa por vértice ANTES da correção (pente_nevoa.py) e o que foi corrigido
VERTICE = {'AguaLago', 'PlantaAquatica', 'TerrenoMistura', 'CapimCartao', 'CapimCartao_GramaCurta', 'CapimVento', 'ChaoNatural', 'ChaoTerraGrama',
           'GotaChuva', 'GramaLamina', 'PisoPraca', 'PocaChuva', 'SetorDistante'}
CORRIGIDOS = {'ChaoTerraGrama', 'ChaoNatural', 'PisoPraca', 'TerrenoMistura'}
DEFEITO = {'LN_piso': 'SIM (triângulos até 340 m) — corrigido', 'Campao_grama_terra': 'SIM (até 94 m; Campão desbotado no fraco) — corrigido',
           'Piso_intertravado': 'risco (até 212 m; sem diferença visível nos pontos medidos) — corrigido', 'TerrenoMistura': 'não (triângulos ≤ 11 m) — corrigido junto'}
def imp(p):
    try: t = open(p + '.meta', encoding='utf-8', errors='ignore').read()
    except Exception: return '?'
    gv = lambda k: (re.search(r'\n\s*%s: (-?\w+)' % k, t) or [None, '?'])[1]
    pc = re.search(r'buildTarget: Standalone\s+maxTextureSize: (\d+)', t); df = re.search(r'buildTarget: DefaultTexturePlatform\s+maxTextureSize: (\d+)', t)
    return 'sRGB%s mip%s str%s máx%s' % (gv('sRGBTexture'), gv('enableMipMap'), gv('streamingMipmaps'), (pc or df).group(1) if (pc or df) else '?')
linhas = []
for guid, n in uso.most_common():
    p = g.get(guid)
    if not p or not p.endswith('.mat') or not PAD.search(os.path.basename(p)): continue
    t = open(p, encoding='utf-8', errors='ignore').read()
    sm = re.search(r'm_Shader: \{fileID: (\d+)(?:, guid: (\w+))?', t)
    sp = g.get(sm.group(2), '') if sm and sm.group(2) else ''
    sh = os.path.splitext(os.path.basename(sp))[0] if sp else ('URP/Lit' if sm and sm.group(2) == '933532a4fcc9baf4fa0491de14d08ed7' else ('glTF/ShaderGraph' if sm else '?'))
    if sm and sm.group(2) == '933532a4fcc9baf4fa0491de14d08ed7': sh = 'URP/Lit'
    elif sp.endswith('.shadergraph') or sp.endswith('.shadergraph.meta'): sh = 'ShaderGraph ' + sh
    nev = 'VÉRTICE→pixel (P08)' if sh in CORRIGIDOS else ('vértice' if sh in VERTICE else 'pixel')
    texs = []
    for m in re.finditer(r'- (_\w+):\n\s+m_Texture: \{fileID: \d+, guid: (\w+)', t):
        tp = g.get(m.group(2))
        if m.group(1) in ('_MainTex',) or not tp: continue
        texs.append('%s=%s[%s]' % (m.group(1), os.path.basename(tp), imp(tp)))
    nome = os.path.splitext(os.path.basename(p))[0]
    linhas.append((nome, n, sh, nev, '; '.join(texs[:4]) + (' …' if len(texs) > 4 else ''), DEFEITO.get(nome, 'não')))
print('| material | slots (cenas) | shader | névoa | texturas principais [import] | defeito P08 |\n|---|---|---|---|---|---|')
for l in linhas: print('| `%s` | %d | %s | %s | %s | %s |' % l)
d = sum(1 for l in linhas if l[5].startswith('SIM')); r = sum(1 for l in linhas if l[5].startswith('risco'))
print('\nTOTAL: %d materiais de grama/terra/chão conferidos | %d com defeito visível + %d em risco | %d corrigidos (4 shaders)' % (len(linhas), d, r, sum(1 for l in linhas if 'P08' in l[3])))
