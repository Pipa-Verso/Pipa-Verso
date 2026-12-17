# Item 11 do lote 01/12/2026 (02/12, Eduardo: "as correções precisam ficar fixadas, o que ta errado nunca mais entra, isso é lei").
# Lista das correções entregues (tools/web/correcoes_fixadas.tsv, versionada) conferida antes de TODO build. Para cada linha exige:
#   (i)  o arquivo-fonte no projeto original tem o md5 fixado — mudou = alguém mexeu: reconferir a correção e atualizar a linha
#        (python conferir_correcoes.py fixar <id> "<data>" "<conferência>" <arquivo>...);
#   (ii) a cópia PipaVerse-Web tem esse mesmo arquivo: o carimbo do web_origem.json é o do original de hoje e, para malha .asset em
#        texto, o conteúdo é igual tirando só a linha m_IsReadable (o único passo que a cópia muda de propósito).
# Qualquer falha = sai com código 1 ("BUILD FALHOU"). Chamado pelo sincronizar.py no fim; também à mão: python conferir_correcoes.py
import os, sys, hashlib, json, re
ORIG = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
DEST = r"D:\Pipa Verse\PipaVerse-Web"
AQUI = os.path.dirname(os.path.abspath(__file__))
TSV = os.path.join(AQUI, 'correcoes_fixadas.tsv')
CAB = 'id\tdata\tarquivo\tmd5\tconferencia'


def md5(c):
    h = hashlib.md5()
    with open(c, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
    return h.hexdigest()


def destino(rel):   # mesmo desvio do sincronizar.py (pipas .glb saem de Resources)
    p = 'Assets/PipaVerse/Resources/PipaRealista/'
    if rel.startswith(p) and rel.endswith(('.glb', '.glb.meta')): return 'Assets/PipaVerse/PipaRealistaFonte/' + rel[len(p):]
    return rel


def sem_legivel(c):
    with open(c, 'rb') as f: t = f.read()
    return re.sub(rb'\n\s*m_IsReadable: [01]\r?\n', b'\n', t)


def linhas():
    if not os.path.isfile(TSV): return []
    out = []
    for l in open(TSV, encoding='utf-8'):
        l = l.rstrip('\r\n')
        if not l or l.startswith('#') or l == CAB: continue
        out.append(l.split('\t'))
    return out


def conferir():
    reg = json.load(open(os.path.join(DEST, 'web_origem.json'), encoding='utf-8'))
    falhas, ok = [], 0
    for idc, data, rel, m, conf in linhas():
        o = os.path.join(ORIG, rel)
        if not os.path.isfile(o): falhas.append(f'{idc} {rel}: sumiu do original'); continue
        if md5(o) != m: falhas.append(f'{idc} {rel}: mudou no original depois de fixada ({conf}) — reconferir e atualizar a linha'); continue
        d = os.path.join(DEST, destino(rel))
        if not os.path.isfile(d): falhas.append(f'{idc} {rel}: não está na cópia'); continue
        so = os.stat(o)
        if reg.get(rel) != f'{so.st_size} {int(so.st_mtime)}': falhas.append(f'{idc} {rel}: a cópia não foi tirada do original de hoje'); continue
        if rel.endswith('.asset') and sem_legivel(o).startswith(b'%YAML') and sem_legivel(o) != sem_legivel(d):
            falhas.append(f'{idc} {rel}: a cópia difere do original (além do m_IsReadable)'); continue
        ok += 1
    print(f'correções fixadas: {ok} OK, {len(falhas)} falhas ({"OK" if not falhas else "BUILD FALHOU"})')
    for f in falhas: print('  FALHA', f)
    return 0 if not falhas else 1


def fixar(idc, data, conf, arquivos):
    ls = [l for l in linhas() if not (l[0] == idc and l[2] in arquivos)]
    for a in arquivos: ls.append([idc, data, a, md5(os.path.join(ORIG, a)), conf])
    with open(TSV, 'w', encoding='utf-8', newline='\n') as h:
        h.write('# Correções entregues ao Eduardo que NUNCA podem voltar (LEI 02/12/2026). Uma linha por arquivo-fonte (caminho no\n'
                '# PipaVerse-Unity63). Conferida por conferir_correcoes.py antes de todo build; arquivo mexido = reconferir e refixar.\n')
        h.write(CAB + '\n')
        for l in ls: h.write('\t'.join(l) + '\n')
    print(f'fixadas {len(arquivos)} linhas de {idc}; total {len(ls)}')


if __name__ == '__main__':
    if len(sys.argv) > 4 and sys.argv[1] == 'fixar': fixar(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5:])
    else: sys.exit(conferir())
