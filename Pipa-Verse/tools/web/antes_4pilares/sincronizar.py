# Cópia do projeto só para a Web (26/10/2026): leva para ..\PipaVerse-Web apenas o que o jogo usa (dependências das cenas do
# build + Resources, lista em dependencias.txt feita por ue/rs/web_medir.cs), todos os scripts e as configurações.
# As imagens já saem reduzidas (cenário 512, personagem/UI 1024); dados lidos por script (legíveis, VAT, LUT) não mudam.
# O projeto do Windows não é tocado. Reaplicável: só recopia o que mudou (data/tamanho).
import os, sys, shutil, re
from concurrent.futures import ProcessPoolExecutor
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
DEST = r"D:\Pipa Verse\PipaVerse-Web"
AQUI = os.path.dirname(os.path.abspath(__file__))
CODIGO = ('.cs', '.asmdef', '.asmref', '.dll', '.jslib', '.jspre', '.rsp', '.cginc', '.hlsl', '.hlslinc', '.compute', '.shader',
          '.shadergraph', '.shadersubgraph', '.uss', '.uxml', '.tss', '.xml', '.so', '.a', '.bundle', '.json')
IMG = ('.png', '.jpg', '.jpeg', '.tga')
NAO_REDUZIR = ('Multidao', 'VAT', 'Vat', 'LUT', 'Lut', 'Fonte', 'Font', 'TextMesh Pro', 'Icones', 'Cursor')
MAX_1024 = ('Resources/TelaInicial', 'Resources/Prologo', 'Personagens/Jogaveis', 'Personagens/digo_novo', '/UI/', 'Hall/Fotos', 'Interface')


def limite(rel):
    if any(k in rel for k in NAO_REDUZIR): return 0
    return 1024 if any(k in rel for k in MAX_1024) else 512


def legivel(meta):
    try: t = open(meta, encoding='utf-8', errors='ignore').read()
    except OSError: return True
    return re.search(r'isReadable: 1', t) is not None or re.search(r'textureType: (6|7|10)\b', t) is not None  # lightmap/cookie/singlechannel


VIDEOS = 'Assets/PipaVerse/Resources/Cutscenes/'


def destino(rel):
    # na Web o vídeo toca por endereço: os .mp4 das cutscenes vão para StreamingAssets (CutsceneVideo.cs), sem .meta
    if rel.startswith(VIDEOS) and rel.endswith('.mp4'): return 'Assets/StreamingAssets/Cutscenes/' + rel[len(VIDEOS):]
    if rel.startswith(VIDEOS) and rel.endswith('.mp4.meta'): return None
    return rel


def copiar(arg):
    rel, antes = arg
    alvo = destino(rel)
    if alvo is None: return rel, None, 0
    o, d = os.path.join(ORIG, rel), os.path.join(DEST, alvo)
    so = os.stat(o); carimbo = f'{so.st_size} {int(so.st_mtime)}'
    if os.path.isfile(d) and antes == carimbo: return rel, carimbo, 0
    os.makedirs(os.path.dirname(d), exist_ok=True)
    m = limite(rel.replace('\\', '/')) if rel.lower().endswith(IMG) else 0
    feito = False
    if m and not legivel(o + '.meta'):
        try:
            from PIL import Image
            Image.MAX_IMAGE_PIXELS = None
            im = Image.open(o)
            if max(im.size) > m:
                s = m / max(im.size); im = im.resize((max(1, round(im.size[0] * s)), max(1, round(im.size[1] * s))), Image.LANCZOS)
                if rel.lower().endswith(('.jpg', '.jpeg')): im.convert('RGB').save(d, quality=92)
                else: im.save(d)
                feito = True
        except Exception as e:
            print('falhou reduzir', rel, e)
    if not feito: shutil.copy2(o, d)
    if rel.lower().endswith('.glb'):   # texturas embutidas (o glTFast importa sem compressão): 512, personagem 1024
        sys.path.insert(0, os.path.dirname(AQUI))
        import glb_reduzir_texturas as grt
        lado = 1024 if any(k in rel for k in ('Personagens/Jogaveis', 'digo_novo', 'EstatuaDigo')) else 512
        try: grt.reduzir(d, lado, DEST, None)
        except Exception as e: print('falhou reduzir glb', rel, e)
    return rel, carimbo, 1


def main():
    deps = [l.strip() for l in open(os.path.join(AQUI, 'dependencias.txt'), encoding='utf-8') if l.strip().startswith('Assets/')]
    lista = set(deps)
    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets')):
        for f in fs:
            if f.lower().endswith(CODIGO): lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace('\\', '/'))
    # metas dos arquivos e de todas as pastas-mãe
    metas = set()
    for p in list(lista):
        metas.add(p + '.meta')
        q = os.path.dirname(p)
        while q and q != 'Assets': metas.add(q + '.meta'); q = os.path.dirname(q)
    lista |= metas
    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets', 'WebGLTemplates')):   # página do jogo na Web (modelo do Eduardo)
        for f in fs: lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace(os.sep, '/'))
    lista.add('Assets/WebGLTemplates.meta')
    for pasta in ('ProjectSettings', 'Packages'):
        for r, ds, fs in os.walk(os.path.join(ORIG, pasta)):
            for f in fs: lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace('\\', '/'))
    lista = sorted(x for x in lista if os.path.isfile(os.path.join(ORIG, x)))
    print('arquivos:', len(lista))
    import json
    reg = os.path.join(DEST, 'web_origem.json')
    car = json.load(open(reg, encoding='utf-8')) if os.path.isfile(reg) else {}
    os.makedirs(DEST, exist_ok=True)
    n = 0
    with ProcessPoolExecutor(8) as ex:
        for rel, c, mud in ex.map(copiar, [(x, car.get(x)) for x in lista], chunksize=64):
            car[rel] = c; n += mud
    json.dump(car, open(reg, 'w', encoding='utf-8'))
    # tira da cópia o que não está mais no original (fora Library/Build)
    quer = set(os.path.normcase(os.path.join(DEST, destino(x))) for x in lista if destino(x))
    # lista dos vídeos da Web (Resources/CutscenesWeb.txt), lida por CutsceneVideo.Existe
    nomes = sorted(os.path.basename(x)[:-4] for x in lista if x.startswith(VIDEOS) and x.endswith('.mp4'))
    open(os.path.join(DEST, 'Assets/PipaVerse/Resources/CutscenesWeb.txt'), 'w', encoding='utf-8').write(chr(10).join(nomes) + chr(10))
    quer.add(os.path.normcase(os.path.join(DEST, 'Assets/PipaVerse/Resources/CutscenesWeb.txt')))
    quer.add(os.path.normcase(os.path.join(DEST, 'Assets/PipaVerse/Resources/CutscenesWeb.txt.meta')))
    sa = os.path.join(DEST, 'Assets', 'StreamingAssets')
    for r, ds, fs in os.walk(sa):
        for f in fs: quer.add(os.path.normcase(os.path.join(r, f)))
    apag = 0
    for pasta in ('Assets', 'ProjectSettings', 'Packages'):
        for r, ds, fs in os.walk(os.path.join(DEST, pasta)):
            for f in fs:
                c = os.path.join(r, f)
                if os.path.normcase(c) in quer: continue
                rel = os.path.relpath(c, DEST).replace('\\', '/')
                if rel.startswith(('Assets/WebOtimizar', 'Assets/WebGerado')): continue   # ferramentas e malhas da própria cópia
                os.remove(c); apag += 1; print("apagado da cópia:", rel)
    print('copiados/atualizados:', n, 'apagados:', apag)
    simbolos_web()


def simbolos_web():
    # a Web compila com os símbolos do Windows, menos GENIES_PACOTE (ferramentas de extração do pacote Genies)
    p = os.path.join(DEST, 'ProjectSettings', 'ProjectSettings.asset'); t = open(p, encoding='utf-8', newline='').read()
    linhas = t.split('\n'); dentro = False
    for i, l in enumerate(linhas):
        if l.startswith('  scriptingDefineSymbols:'): dentro = True; continue
        if dentro and not l.startswith('    '): break
        if dentro and l.startswith('    WebGL: '):
            linhas[i] = '    WebGL: GENIES_SDK;TOOLBOX_FORCE_DEFAULT_LISTS;UNITY_POST_PROCESSING_STACK_V2' + ('\r' if l.endswith('\r') else '')
    open(p, 'w', encoding='utf-8', newline='').write('\n'.join(linhas))
    print('símbolos da Web gravados')


if __name__ == '__main__':
    simbolos_web() if '--simbolos' in sys.argv else main()
