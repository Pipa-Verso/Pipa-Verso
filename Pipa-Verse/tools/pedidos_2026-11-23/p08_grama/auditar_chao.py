"""P08 — auditoria dos materiais de chão/grama em uso na cidade (fonte + setores).
Para cada material: shader, texturas (existe? tamanho, modo, cor média, import sRGB/tipo/streaming/tam. máx.), suavidade,
reflexo de ambiente. Uso: python auditar_chao.py <guid.json> <idx.json> [idx_setores...]"""
import json, re, sys, os, collections
from PIL import Image
g = json.load(open(sys.argv[1]))
uso = collections.Counter()
for f in sys.argv[2:]:
    for r in json.load(open(f)):
        for m in r['mats']: uso[m] += 1
PAD = re.compile(r'gram|grass|chao|chão|terra|terren|capim|campo|campao|lote|baldio|soil|ground|dirt|ln_piso|canteiro', re.I)
def meta(p):
    t = open(p + '.meta', encoding='utf-8', errors='ignore').read()
    get = lambda k: (re.search(r'\n\s*%s: (-?\w+)' % k, t) or [None, '?'])[1]
    return dict(sRGB=get('sRGBTexture'), tipo=get('textureType'), stream=get('streamingMipmaps'), mip=get('enableMipMap'))
for guid, n in uso.most_common():
    p = g.get(guid)
    if not p or not p.endswith('.mat') or not PAD.search(os.path.basename(p)) and 'Vegetacao' not in p: continue
    t = open(p, encoding='utf-8').read()
    sh = re.search(r'm_Shader: \{fileID: (\d+)(?:, guid: (\w+))?', t)
    shn = g.get(sh.group(2), sh.group(1) + ':' + str(sh.group(2))) if sh else '?'
    print('\n## %s  (slots %d)\n   shader %s' % (p, n, shn))
    for k in ['_Smoothness', '_Metallic', '_EnvironmentReflections', '_Suavidade', '_GlossMapScale']:
        m = re.search(r'- %s: ([-\d.e]+)' % k, t)
        if m: print('   %s=%s' % (k, m.group(1)), end='')
    print('   kw:', ' '.join(re.findall(r'- (_[A-Z_]+)\n', t.split('m_InvalidKeywords')[0])))
    for m in re.finditer(r'- (_\w+):\n\s+m_Texture: \{fileID: (-?\d+)(?:, guid: (\w+))?', t):
        if m.group(2) == '0': continue
        tp = g.get(m.group(3))
        if not tp: print('   %-14s FALTA (guid %s)' % (m.group(1), m.group(3))); continue
        try:
            im = Image.open(tp); med = im.convert('RGB').resize((1, 1), Image.BOX).getpixel((0, 0))
            print('   %-14s %s %sx%s %s média%s %s' % (m.group(1), os.path.basename(tp), im.size[0], im.size[1], im.mode, med, meta(tp)))
        except Exception as e:
            print('   %-14s %s (%s)' % (m.group(1), tp, e))
