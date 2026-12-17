# Item 11 do lote 01/12/2026 (02/12, Eduardo: "o que tava errado nunca mais pode entrar em uma compilação ... não podem haver
# regressões nunca"). Porta 4.1 da análise (tools/pedidos_2026-12-01/11_vidros_tremendo/ANALISE.md): os passos da cópia
# (WebLod, WebCirurgia, WebGlbNaoLegivelCenas, WebSetoresCenas) reaproveitam a malha gerada que JÁ existe em Assets/WebGerado/<pasta>
# pela chave guid_nome_triângulos — que não muda quando a fonte é corrigida sem mudar a contagem de triângulos (T18, T03b). Assim a
# build levava a malha de ANTES da correção. A pasta nunca era limpa (sincronizar.py pula Assets/WebGerado).
#
# Regra deste arquivo: TODA malha gerada cuja fonte mudou (ou sumiu) depois de ser gerada é APAGADA antes do build (lei
# substituído = apagado); o passo do Unity a refaz da fonte de hoje. Quem citava a gerada apagada (prefab/cena/material da cópia) volta
# a ser a do projeto original, para o passo reaplicar sobre a fonte nova (nunca fica referência quebrada nem velha).
#   - O nome de toda gerada começa pelo guid da fonte (32 hex): <guid-fonte>_... .asset.
#   - Conteúdo: md5 da fonte + md5 do .meta dela (configuração de importação), gravado em WebGerado_fontes.json (raiz da cópia,
#     fora de Assets) pelo comando "gravar" DEPOIS de um build com sucesso.
#   - Gerada sem registro (1ª vez, ou build que falhou): fica só se for mais nova que a fonte (mesma medida do cache_velho.py).
#   - Em cadeia: gerada feita de outra gerada apagada também é apagada (repete até não sobrar nenhuma).
#
# Uso:  python derivados.py limpar [--simular]   (chamado pelo sincronizar.py no fim de toda sincronização)
#       python derivados.py gravar               (chamado pelo script de build depois de "resultado Succeeded")
#       python derivados.py conferir             (0 gerada velha = OK, senão sai com código 1 — "BUILD FALHOU")
import os, sys, json, hashlib, re, shutil
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
DEST = r"D:\Pipa Verse\PipaVerse-Web"
PASTAS = ('Lod', 'Cirurgia', 'MalhaGlb', 'MalhasSetor', 'ColisorSo', 'PisosCelula')
GERADO = os.path.join(DEST, 'Assets', 'WebGerado')
REG = os.path.join(DEST, 'WebGerado_fontes.json')
GUID = re.compile(r'^([0-9a-f]{32})_')
CITA = re.compile(rb'guid: ([0-9a-f]{32})')
YAML = ('.prefab', '.unity', '.mat', '.asset', '.controller', '.overrideController', '.playable', '.lighting')


def mapa_guids():
    """guid -> caminho (relativo à cópia) de todo arquivo de Assets/Packages da cópia, lido dos .meta."""
    m = {}
    for raiz in ('Assets', 'Packages'):
        for r, ds, fs in os.walk(os.path.join(DEST, raiz)):
            for f in fs:
                if not f.endswith('.meta'): continue
                c = os.path.join(r, f)
                try:
                    with open(c, encoding='utf-8', errors='ignore') as h:
                        for _ in range(4):
                            l = h.readline()
                            if l.startswith('guid:'): m[l.split(':', 1)[1].strip()] = os.path.relpath(c[:-5], DEST).replace(os.sep, '/'); break
                except OSError: pass
    return m


_hash = {}
def conteudo(rel):
    """md5 da fonte + md5 do .meta (a configuração de importação também muda a malha)."""
    if rel in _hash: return _hash[rel]
    h = hashlib.md5()
    for c in (os.path.join(DEST, rel), os.path.join(DEST, rel) + '.meta'):
        try:
            with open(c, 'rb') as f:
                for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
        except OSError: h.update(b'-')
    _hash[rel] = h.hexdigest(); return _hash[rel]


def geradas():
    """(rel da gerada, guid da fonte, guid da própria gerada) de toda malha gerada nas pastas de cache."""
    out = []
    for p in PASTAS:
        d = os.path.join(GERADO, p)
        if not os.path.isdir(d): continue
        for f in os.listdir(d):
            if f.endswith('.meta'): continue
            m = GUID.match(f)
            if not m: continue
            rel = f'Assets/WebGerado/{p}/{f}'
            proprio = None
            try:
                with open(os.path.join(d, f + '.meta'), encoding='utf-8', errors='ignore') as h:
                    for _ in range(4):
                        l = h.readline()
                        if l.startswith('guid:'): proprio = l.split(':', 1)[1].strip(); break
            except OSError: pass
            out.append((rel, m.group(1), proprio))
    return out


def velhas(mapa, reg):
    """Conjunto das geradas que não podem entrar no build, com o motivo de cada uma."""
    lista = geradas(); fora = {}
    for rel, gf, _ in lista:
        fonte = mapa.get(gf)
        if not fonte or not os.path.isfile(os.path.join(DEST, fonte)): fora[rel] = 'fonte sumiu'; continue
        if rel in reg:
            if reg[rel] != conteudo(fonte): fora[rel] = 'fonte mudou (conteúdo) depois de gerada: ' + fonte
        elif os.path.getmtime(os.path.join(DEST, rel)) <= max(os.path.getmtime(os.path.join(DEST, fonte)), os.path.getmtime(os.path.join(DEST, fonte) + '.meta') if os.path.isfile(os.path.join(DEST, fonte) + '.meta') else 0):
            fora[rel] = 'sem registro e mais velha que a fonte: ' + fonte
    # cadeia: gerada feita de uma gerada que vai ser apagada
    while True:
        guids_fora = {g for rel, _, g in lista if rel in fora and g}
        novas = {rel: 'fonte é gerada apagada' for rel, gf, _ in lista if rel not in fora and gf in guids_fora}
        if not novas: break
        fora.update(novas)
    return fora, lista


def quem_cita(guids):
    """Arquivos YAML da cópia, fora das pastas de cache, que citam algum destes guids."""
    alvo = {g.encode() for g in guids}; achados = []
    caches = tuple(os.path.normcase(os.path.join(GERADO, p)) for p in PASTAS)
    for r, ds, fs in os.walk(os.path.join(DEST, 'Assets')):
        if os.path.normcase(r).startswith(caches): continue
        for f in fs:
            if not f.endswith(YAML): continue
            c = os.path.join(r, f)
            try:
                with open(c, 'rb') as h: t = h.read()
            except OSError: continue
            if not t.startswith(b'%YAML'): continue
            if any(g in alvo for g in set(CITA.findall(t))): achados.append(os.path.relpath(c, DEST).replace(os.sep, '/'))
    return achados


def origem_de(rel):
    """Caminho no projeto original de um arquivo da cópia (inverso do destino() do sincronizar.py) ou None."""
    if rel.startswith('Assets/PipaVerse/PipaRealistaFonte/'): rel = 'Assets/PipaVerse/Resources/PipaRealista/' + rel[len('Assets/PipaVerse/PipaRealistaFonte/'):]
    o = os.path.join(ORIG, rel)
    return o if os.path.isfile(o) else None


def limpar(simular=False):
    reg = json.load(open(REG, encoding='utf-8')) if os.path.isfile(REG) else {}
    mapa = mapa_guids()
    fora, lista = velhas(mapa, reg)
    motivos = {}
    for m in fora.values(): k = m.split(':')[0]; motivos[k] = motivos.get(k, 0) + 1
    print(f'derivados: {len(lista)} malhas geradas; {len(fora)} velhas para apagar {motivos}')
    guids = {g for rel, _, g in lista if rel in fora and g}
    citam = quem_cita(guids) if guids else []
    voltam = [(c, origem_de(c)) for c in citam]
    sem_origem = [c for c, o in voltam if not o]
    print(f'derivados: {len(citam)} arquivos da cópia citam as velhas; {len(citam) - len(sem_origem)} voltam ao original; '
          f'{len(sem_origem)} só existem na cópia (refeitos pelo build): {sem_origem[:10]}')
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'relatorio_derivados.txt'), 'w', encoding='utf-8') as h:
        h.write(f"{'SIMULAÇÃO' if simular else 'APAGADAS'}: {len(fora)} de {len(lista)}\n")
        for rel, m in sorted(fora.items()): h.write(f'{rel}\t{m}\n')
        h.write(f'\nVOLTAM AO ORIGINAL ({len(citam) - len(sem_origem)}):\n' + '\n'.join(c for c, o in voltam if o) + '\n')
        h.write(f'\nSÓ NA CÓPIA ({len(sem_origem)}):\n' + '\n'.join(sem_origem) + '\n')
    if simular: return len(fora)
    for rel in fora:
        for c in (os.path.join(DEST, rel), os.path.join(DEST, rel) + '.meta'):
            if os.path.isfile(c): os.remove(c)
        reg.pop(rel, None)
    for c, o in voltam:
        if o: shutil.copy2(o, os.path.join(DEST, c))
    for rel in [r for r in reg if not os.path.isfile(os.path.join(DEST, r))]: reg.pop(rel)
    json.dump(reg, open(REG, 'w', encoding='utf-8'))
    print(f'derivados: apagadas {len(fora)}; {len(citam) - len(sem_origem)} arquivos voltaram ao original')
    return len(fora)


def gravar():
    """Depois do build com sucesso: guarda o conteúdo da fonte de cada gerada (a próxima limpeza compara com ele)."""
    mapa = mapa_guids(); reg = {}
    for rel, gf, _ in geradas():
        fonte = mapa.get(gf)
        if fonte and os.path.isfile(os.path.join(DEST, fonte)): reg[rel] = conteudo(fonte)
    json.dump(reg, open(REG, 'w', encoding='utf-8'))
    print(f'derivados: registro gravado com {len(reg)} malhas geradas')


def conferir():
    reg = json.load(open(REG, encoding='utf-8')) if os.path.isfile(REG) else {}
    fora, lista = velhas(mapa_guids(), reg)
    print(f'conferência dos derivados: {len(fora)} malhas geradas velhas de {len(lista)} ({"OK" if not fora else "BUILD FALHOU"})')
    for rel, m in list(fora.items())[:20]: print('  velha:', rel, '-', m)
    return 0 if not fora else 1


if __name__ == '__main__':
    a = sys.argv[1] if len(sys.argv) > 1 else ''
    if a == 'limpar': limpar('--simular' in sys.argv)
    elif a == 'gravar': gravar()
    elif a == 'conferir': sys.exit(conferir())
    else: print(__doc__ or 'uso: derivados.py limpar [--simular] | gravar | conferir'); sys.exit(2)
