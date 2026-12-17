# Cópia do projeto só para a Web (26/10/2026): leva para ..\PipaVerse-Web apenas o que o jogo usa (dependências das cenas do
# build + Resources, lista em dependencias.txt feita por ue/rs/web_medir.cs), todos os scripts e as configurações.
# As imagens já saem reduzidas (cenário 1024, interface/céu/fotos 2048); dados lidos por script (legíveis, VAT, LUT) não mudam.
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
# 27/10/2026 (plano do Eduardo, pilar 1): interface, logo, telas, céu e fotos até 2048 (intactas); cenário e personagens 1024
MAX_2048 = ('Resources/Mapa', 'Resources/TelaInicial', 'Resources/Prologo', '/UI/', 'Hall/Fotos', 'Fotos', 'Interface', 'Logo', 'logo', 'Ceu', 'ceu', 'Sky', 'sky', 'WebGLTemplates')


def limite(rel):
    if any(k in rel for k in NAO_REDUZIR): return 0
    return 2048 if any(k in rel for k in MAX_2048) else 1024


def legivel(meta):
    try: t = open(meta, encoding='utf-8', errors='ignore').read()
    except OSError: return True
    return re.search(r'isReadable: 1', t) is not None or re.search(r'textureType: (6|7|10)\b', t) is not None  # lightmap/cookie/singlechannel


VIDEOS = 'Assets/PipaVerse/Resources/Cutscenes/'
PIPAS = 'Assets/PipaVerse/Resources/PipaRealista/'


def destino(rel):
    # na Web o vídeo toca por endereço: os .mp4 das cutscenes vão para StreamingAssets (CutsceneVideo.cs), sem .meta
    if rel.startswith(VIDEOS) and rel.endswith('.mp4'): return 'Assets/StreamingAssets/Cutscenes/' + rel[len(VIDEOS):]
    if rel.startswith(VIDEOS) and rel.endswith('.mp4.meta'): return None
    # pipas: o .glb sai de Resources (WebCirurgia.Pipas grava no lugar um prefab com o mesmo nome e as malhas reduzidas)
    if rel.startswith(PIPAS) and (rel.endswith('.glb') or rel.endswith('.glb.meta')): return 'Assets/PipaVerse/PipaRealistaFonte/' + rel[len(PIPAS):]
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
    if os.path.isfile(d) and not os.access(d, os.W_OK):
        import stat; os.chmod(d, stat.S_IWRITE)   # somente leitura (ex.: arquivo de pacote)
    if not feito: shutil.copy2(o, d)
    if rel.lower().endswith('.glb'):   # texturas embutidas (o glTFast importa sem compressão): até 1024
        sys.path.insert(0, os.path.dirname(AQUI))
        import glb_reduzir_texturas as grt
        lado = 1024
        try: grt.reduzir(d, lado, DEST, None)
        except Exception as e: print('falhou reduzir glb', rel, e)
    return rel, carimbo, 1


def main():
    deps = [l.strip() for l in open(os.path.join(AQUI, 'dependencias.txt'), encoding='utf-8') if l.strip().startswith('Assets/')]
    lista = set(deps)
    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets')):
        for f in fs:
            if f.lower().endswith(CODIGO): lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace('\\', '/'))
    # 28/10/2026: o .gltf lê a malha/animação (.bin) e as texturas de arquivos AO LADO, que o Unity não lista como dependência —
    # sem eles personagens, NPCs, árvores e móveis sumiam do build. Leva todos os arquivos da pasta de cada dependência
    # (menos cenas e .blend que não são do build)
    cenas_build = set(x for x in deps if x.endswith('.unity'))
    for p in list(lista):
        if not p.startswith('Assets/'): continue
        pasta = os.path.dirname(os.path.join(ORIG, p))
        if not os.path.isdir(pasta): continue
        for f in os.listdir(pasta):
            c = os.path.join(pasta, f)
            if not os.path.isfile(c) or f.endswith(('.meta', '.blend', '.blend1')): continue
            rel = os.path.relpath(c, ORIG).replace(os.sep, '/')
            if rel.endswith('.unity') and rel not in cenas_build: continue
            lista.add(rel)
    # 04/11/2026: tudo que está em Resources entra no build (o jogo carrega por nome); a lista de dependências é de antes de
    # arquivos novos (ex.: Resources/Mapa/foto_aerea.png, etapa 2 do plano de otimização) — sem isto ficavam de fora
    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets', 'PipaVerse', 'Resources')):
        for f in fs:
            if not f.endswith(('.meta', '.blend', '.blend1')): lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace(os.sep, '/'))
    lista |= refs_avatar()
    # fontes que só o build do Windows usa (BuildWindows.Gerar -> PrepararAnimacoesGenies gera Resources/AnimacoesJogadorGenies)
    for x in ('Assets/PipaVerse/Animacoes/Quaternius/Quaternius_UAL.fbx', 'Assets/PipaVerse/Animacoes/Genies/genies_pegar_chao_genies.fbx'):
        lista.add(x)
    # configurações de Addressables (BuildWindows.ConteudoAddressables) inteiras
    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets', 'AddressableAssetsData')):
        for f in fs:
            if not f.endswith('.meta'): lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace(os.sep, '/'))
    # 29/11/2026 (i04, ícone do jogo): a textura do ícone só é citada pelo ProjectSettings (PlayerSettings.SetIcons), não por
    # cena — não entra na dependencias.txt; sem isto a cópia não a recebia (e a apagava) e o .exe saía com o ícone do Unity
    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets', 'PipaVerse', 'UI', 'Icone')):
        for f in fs:
            if not f.endswith('.meta'): lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace(os.sep, '/'))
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
    lista = sorted(x for x in lista if os.path.isfile(os.path.join(ORIG, x)) and '/.git/' not in x)   # .git dos pacotes não vai
    # 29/10/2026, LEI do Eduardo: o pacote Genies NUNCA entra (o avatar é nosso, feito por engenharia reversa): nem o pacote
    # embutido em Packages, nem as configurações dele em Assets/Genies (as roupas extraídas em Assets/Genies ficam)
    lista = [x for x in lista if not sem_genies(x)]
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
    quer.add(os.path.normcase(os.path.join(DEST, 'Assets', 'StreamingAssets.meta')))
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
                if rel.startswith(('Assets/WebOtimizar', 'Assets/WebGerado', 'Assets/PipaVerse/PipaRealistaFonte.meta')): continue
                if rel.startswith(PIPAS) and rel.endswith(('.prefab', '.prefab.meta')) and ('_LOD' in rel or '_Montagem' in rel): continue   # prefabs das pipas da Web   # ferramentas e malhas da própria cópia
                if '/.git/' in rel: continue
                if not os.access(c, os.W_OK):
                    import stat; os.chmod(c, stat.S_IWRITE)
                os.remove(c); apag += 1; print("apagado da cópia:", rel)
    print('copiados/atualizados:', n, 'apagados:', apag)
    lock_sem_genies()
    simbolos_web()
    # 02/12/2026 (item 11, LEI do Eduardo: nenhuma regressão nas compilações): o código do pipeline vem SÓ do versionado
    # (tools/web/*.cs); as malhas geradas de fonte velha são APAGADAS (derivados.py); as correções fixadas são conferidas.
    codigo_pipeline()
    sys.path.insert(0, AQUI)
    import derivados, conferir_correcoes
    derivados.limpar()
    if conferir_correcoes.conferir() != 0: sys.exit('SINCRONIZAÇÃO FALHOU: correção fixada não confere (ver acima)')


def codigo_pipeline(so_conferir=False):
    # o código que monta a build (Assets/WebOtimizar/Editor da cópia) é o de tools/web (git do jogo). Se a cópia foi editada
    # direto e é mais nova que o versionado, a sincronização FALHA (traga para tools/web primeiro) — nunca some uma correção do
    # pipeline nem volta código velho.
    ed = os.path.join(DEST, 'Assets', 'WebOtimizar', 'Editor'); os.makedirs(ed, exist_ok=True)
    fontes = {f for f in os.listdir(AQUI) if f.endswith('.cs')}
    erros, n = [], 0
    for f in sorted(fontes):
        o, d = os.path.join(AQUI, f), os.path.join(ed, f)
        if os.path.isfile(d) and open(o, 'rb').read() == open(d, 'rb').read(): continue
        if os.path.isfile(d) and os.path.getmtime(d) > os.path.getmtime(o):
            erros.append(f + ' (a cópia é mais nova que tools/web)'); continue
        if so_conferir: erros.append(f + ' (tools/web mais novo: o próximo sync copia)'); continue
        shutil.copy2(o, d); n += 1; print('pipeline: copiado de tools/web:', f)
    for f in os.listdir(ed):
        if f.endswith('.cs') and f not in fontes: erros.append(f + ' (só existe na cópia)')
    if so_conferir:
        print('pipeline: ' + ('IGUAL ao versionado (tools/web)' if not erros else 'DIVERGE: ' + '; '.join(erros)))
        return 1 if erros else 0
    if erros: sys.exit('SINCRONIZAÇÃO FALHOU: código do pipeline fora do versionado: ' + '; '.join(erros))
    print('pipeline: código igual ao versionado (tools/web);', n, 'atualizados')


def refs_avatar():
    # 11/11/2026 (Eduardo: no guarda-roupa da build as roupas que NÓS fizemos apareciam só com o nome, sem a foto): o catálogo
    # (Resources/AvatarProprio/Catalogo.asset) e as peças apontam para arquivos FORA de Resources — as miniaturas novas de
    # 03/11 (AvatarProprio/ReeloWear/IconesSemFundo), malhas, materiais e texturas das peças. A dependencias.txt é anterior
    # e não tinha a pasta das miniaturas, então a cópia ficava sem elas e o ícone virava nulo no build (o cartão cai no texto).
    # Fecha as referências por guid: tudo de Assets/PipaVerse/AvatarProprio que o catálogo/peças (e os materiais deles) citam.
    base = os.path.join(ORIG, 'Assets', 'PipaVerse', 'AvatarProprio')
    por_guid = {}
    for r, ds, fs in os.walk(base):
        for f in fs:
            if not f.endswith('.meta'): continue
            try:
                with open(os.path.join(r, f), encoding='utf-8', errors='ignore') as h:
                    h.readline(); g = h.readline().split('guid:')[-1].strip()
            except OSError: continue
            alvo = os.path.join(r, f[:-5])
            if os.path.isfile(alvo): por_guid[g] = os.path.relpath(alvo, ORIG).replace(os.sep, '/')
    achar = re.compile(r'guid: ([0-9a-f]{32})')
    fila = []
    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets', 'PipaVerse', 'Resources', 'AvatarProprio')):
        for f in fs:
            if f.endswith(('.asset', '.mat', '.prefab')): fila.append(os.path.join(r, f))
    vistos, achados = set(), set()
    while fila:
        c = fila.pop()
        if c in vistos: continue
        vistos.add(c)
        try: t = open(c, encoding='utf-8', errors='ignore').read()
        except OSError: continue
        if not t.startswith('%YAML'): continue   # .asset binário: sem guids legíveis
        for g in set(achar.findall(t)):
            rel = por_guid.get(g)
            if rel and rel not in achados:
                achados.add(rel)
                if rel.endswith(('.mat', '.prefab')): fila.append(os.path.join(ORIG, rel))   # malha/textura .asset: não citam outros
    print('referências do catálogo do avatar fora de Resources:', len(achados))
    return achados


GENIES_FORA = ('Packages/com.genies.', 'Assets/Genies/Resources', 'Assets/Genies/NAF', 'Assets/Genies/ServiceManagement', 'Assets/Genies/link.xml')


def sem_genies(rel):
    return rel.startswith(GENIES_FORA)


def lock_sem_genies():
    # o packages-lock.json vem do original e cita o pacote Genies embutido: na cópia a entrada sai
    p = os.path.join(DEST, 'Packages', 'packages-lock.json')
    if not os.path.isfile(p): return
    import json
    d = json.load(open(p, encoding='utf-8'))
    tirar = [k for k in d.get('dependencies', {}) if k.startswith('com.genies')]
    for k in tirar: del d['dependencies'][k]
    if tirar: json.dump(d, open(p, 'w', encoding='utf-8'), indent=2); print('lock sem Genies:', tirar)


def simbolos_web():
    # 28/10/2026: a cópia é a versão OTIMIZADA de Windows, Android (e Web): todas com PV_OTIMIZADO (as otimizações do plano de
    # 27/10 no código: SMAA, 100% de resolução, corte por camada, carro com caixa, trânsito leve). Windows mantém os símbolos de
    # sempre; NENHUM alvo leva GENIES_PACOTE (29/10/2026, LEI: o pacote Genies nunca entra no build)
    base = 'GENIES_SDK;TOOLBOX_FORCE_DEFAULT_LISTS;UNITY_POST_PROCESSING_STACK_V2'
    quer = {'WebGL': base + ';PV_OTIMIZADO', 'Android': base + ';PV_OTIMIZADO', 'Standalone': base + ';PV_OTIMIZADO'}
    p = os.path.join(DEST, 'ProjectSettings', 'ProjectSettings.asset'); t = open(p, encoding='utf-8', newline='').read()
    linhas = t.split('\n')
    inicio = next((i for i, l in enumerate(linhas) if l.startswith('  scriptingDefineSymbols:')), None)
    if inicio is None: raise RuntimeError('ProjectSettings.asset sem scriptingDefineSymbols')
    fim = inicio + 1
    while fim < len(linhas) and linhas[fim].startswith('    '): fim += 1
    eol = '\r' if '\r\n' in t else ''
    presentes = set()
    for i in range(inicio + 1, fim):
        for alvo, simb in quer.items():
            if linhas[i].startswith('    ' + alvo + ': '):
                linhas[i] = '    ' + alvo + ': ' + simb + eol
                presentes.add(alvo)
                break
    faltantes = ['    ' + alvo + ': ' + simb + eol for alvo, simb in quer.items() if alvo not in presentes]
    linhas[fim:fim] = faltantes
    open(p, 'w', encoding='utf-8', newline='').write('\n'.join(linhas))
    print('símbolos gravados (Windows, Android e Web com PV_OTIMIZADO)')


def avatar_originais():
    # 28/10/2026: antes do build Android, as texturas .asset do avatar voltam ao original (BC7 2048) para virar ASTC a partir
    # dele (WebOtimizar.TexturasAvatarAndroid), sem comprimir de novo o que já foi comprimido em DXT
    n = 0
    for pasta in ('Assets/PipaVerse/AvatarProprio',):
        for r, ds, fs in os.walk(os.path.join(ORIG, pasta)):
            for f in fs:
                if not f.endswith('.asset') or 'Texturas' not in r: continue
                o = os.path.join(r, f); d = os.path.join(DEST, os.path.relpath(o, ORIG))
                if os.path.isfile(d): shutil.copy2(o, d); n += 1
    print('texturas originais do avatar recopiadas:', n)


if __name__ == '__main__':
    if '--conferir-pipeline' in sys.argv: sys.exit(codigo_pipeline(True))   # só confere tools/web x cópia, sem copiar nada
    simbolos_web() if '--simbolos' in sys.argv else avatar_originais() if '--avatar' in sys.argv else main()
