# -*- coding: utf-8 -*-
"""Mapa de memoria de um processo vivo, SO LEITURA (agente TT, 06/11/2026).

Uso: python mapa_memoria.py <pid> <saida.json>

Faz VirtualQueryEx em todo o espaco, soma commit por tipo (private/mapped/image),
protecao e tamanho da alocacao; mede o que esta residente (QueryWorkingSetEx);
identifica segmentos de heap NT (assinatura 0xFFEEFFEE), segment heap (0xDDEEDDEE),
blocos grandes de HeapAlloc (cabecalho _HEAP_VIRTUAL_ALLOC_ENTRY apontando p/ heap)
e le amostras de cada regiao grande (fracao de zeros, primeiros bytes).
Nao escreve nada no processo.
"""
import ctypes, ctypes.wintypes as wt, json, sys, collections, struct

k32 = ctypes.WinDLL('kernel32', use_last_error=True)
psapi = ctypes.WinDLL('psapi', use_last_error=True)
ntdll = ctypes.WinDLL('ntdll')

PROCESS_QUERY_INFORMATION = 0x400
PROCESS_VM_READ = 0x10
MEM_COMMIT = 0x1000; MEM_RESERVE = 0x2000; MEM_FREE = 0x10000
MEM_PRIVATE = 0x20000; MEM_MAPPED = 0x40000; MEM_IMAGE = 0x1000000
TIPOS = {MEM_PRIVATE: 'private', MEM_MAPPED: 'mapped', MEM_IMAGE: 'image'}
PROT = {0x01: 'NOACCESS', 0x02: 'R', 0x04: 'RW', 0x08: 'WC(copy)', 0x10: 'X', 0x20: 'RX',
        0x40: 'RWX', 0x80: 'RWXC'}


class MBI(ctypes.Structure):
    _fields_ = [('BaseAddress', ctypes.c_uint64), ('AllocationBase', ctypes.c_uint64),
                ('AllocationProtect', wt.DWORD), ('PartitionId', wt.WORD), ('_a', wt.WORD),
                ('RegionSize', ctypes.c_uint64), ('State', wt.DWORD), ('Protect', wt.DWORD),
                ('Type', wt.DWORD), ('_b', wt.DWORD)]


class WSEX(ctypes.Structure):
    _fields_ = [('VirtualAddress', ctypes.c_uint64), ('Attr', ctypes.c_uint64)]


k32.OpenProcess.restype = wt.HANDLE
k32.VirtualQueryEx.argtypes = [wt.HANDLE, ctypes.c_uint64, ctypes.POINTER(MBI), ctypes.c_size_t]
k32.VirtualQueryEx.restype = ctypes.c_size_t
k32.ReadProcessMemory.argtypes = [wt.HANDLE, ctypes.c_uint64, ctypes.c_void_p, ctypes.c_size_t,
                                  ctypes.POINTER(ctypes.c_size_t)]
psapi.GetMappedFileNameW.argtypes = [wt.HANDLE, ctypes.c_uint64, wt.LPWSTR, wt.DWORD]
psapi.QueryWorkingSetEx.argtypes = [wt.HANDLE, ctypes.c_void_p, wt.DWORD]

PAGE = 4096


def prot_nome(p):
    base = PROT.get(p & 0xFF, hex(p & 0xFF))
    if p & 0x100: base += '+GUARD'
    if p & 0x200: base += '+NOCACHE'
    if p & 0x400: base += '+WRITECOMBINE'
    return base


def ler(h, addr, n):
    buf = ctypes.create_string_buffer(n)
    lido = ctypes.c_size_t(0)
    if not k32.ReadProcessMemory(h, addr, buf, n, ctypes.byref(lido)):
        return None
    return buf.raw[:lido.value]


def residentes(h, base, tam):
    """Paginas residentes (valid bit) numa faixa; amostra ate 4096 paginas."""
    npag = tam // PAGE
    passo = max(1, npag // 4096)
    idx = list(range(0, npag, passo))
    arr = (WSEX * len(idx))()
    for i, p in enumerate(idx):
        arr[i].VirtualAddress = base + p * PAGE
    if not psapi.QueryWorkingSetEx(h, arr, ctypes.sizeof(arr)):
        return None
    val = sum(1 for e in arr if e.Attr & 1)
    return val / len(idx)


def main():
    pid = int(sys.argv[1]); saida = sys.argv[2]
    h = k32.OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ, False, pid)
    if not h:
        raise SystemExit('OpenProcess falhou %d' % ctypes.get_last_error())

    # heaps do PEB
    class PBI(ctypes.Structure):
        _fields_ = [('ExitStatus', ctypes.c_uint64), ('Peb', ctypes.c_uint64), ('a', ctypes.c_uint64),
                    ('b', ctypes.c_uint64), ('Pid', ctypes.c_uint64), ('Ppid', ctypes.c_uint64)]
    pbi = PBI(); rl = wt.ULONG()
    ntdll.NtQueryInformationProcess(h, 0, ctypes.byref(pbi), ctypes.sizeof(pbi), ctypes.byref(rl))
    peb = ler(h, pbi.Peb, 0x100)
    nheaps = struct.unpack_from('<I', peb, 0xE8)[0]
    pheaps = struct.unpack_from('<Q', peb, 0xF0)[0]
    heaps = list(struct.unpack('<%dQ' % nheaps, ler(h, pheaps, 8 * nheaps)))
    heapset = set(heaps)

    regs = []
    addr = 0; m = MBI(); nome = ctypes.create_unicode_buffer(1024)
    while addr < 0x7FFFFFFF0000:
        if not k32.VirtualQueryEx(h, addr, ctypes.byref(m), ctypes.sizeof(m)):
            break
        if m.State == MEM_COMMIT:
            fn = ''
            if m.Type in (MEM_IMAGE, MEM_MAPPED):
                if psapi.GetMappedFileNameW(h, m.BaseAddress, nome, 1024):
                    fn = nome.value
            regs.append(dict(base=m.BaseAddress, ab=m.AllocationBase, size=m.RegionSize,
                             type=TIPOS.get(m.Type, hex(m.Type)), prot=prot_nome(m.Protect),
                             file=fn))
        addr = m.BaseAddress + m.RegionSize

    # agrupa por alocacao
    alocs = collections.OrderedDict()
    for r in regs:
        a = alocs.setdefault(r['ab'], dict(ab=r['ab'], type=r['type'], commit=0, regs=0,
                                            prots=collections.Counter(), file=r['file']))
        a['commit'] += r['size']; a['regs'] += 1; a['prots'][r['prot']] += r['size']
    # tamanho reservado de cada alocacao
    for ab, a in alocs.items():
        tot = 0; p = ab
        while True:
            if not k32.VirtualQueryEx(h, p, ctypes.byref(m), ctypes.sizeof(m)): break
            if m.AllocationBase != ab or m.State == MEM_FREE: break
            tot += m.RegionSize; p = m.BaseAddress + m.RegionSize
        a['reserva'] = tot

    # classifica alocacoes privadas
    for ab, a in alocs.items():
        a['classe'] = ''
        if a['type'] != 'private':
            continue
        cab = ler(h, ab, 0x40) or b''
        if len(cab) >= 0x30:
            sig = struct.unpack_from('<I', cab, 0x10)[0]
            fl, bl = struct.unpack_from('<QQ', cab, 0)
            if ab in heapset:
                a['classe'] = 'heap_base(%s)' % ('NT' if sig == 0xFFEEFFEE else 'segment' if sig == 0xDDEEDDEE else hex(sig))
            elif sig == 0xFFEEFFEE:
                hp = struct.unpack_from('<Q', cab, 0x28)[0]
                a['classe'] = 'heap_segmento_NT(heap=%x)' % hp
            elif sig == 0xDDEEDDEE:
                a['classe'] = 'segment_heap'
            else:
                # bloco grande do heap NT: Flink/Blink apontam para lista do heap ou p/ outro bloco grande
                for hb in heaps:
                    if hb <= fl < hb + 0x400 or hb <= bl < hb + 0x400:
                        a['classe'] = 'heap_bloco_grande(heap=%x)' % hb
                        break
        a['cab'] = cab[:32].hex()

    # bloco grande cujo Flink aponta para outro bloco grande: propaga
    for _ in range(3):
        grandes = {ab for ab, a in alocs.items() if a['classe'].startswith('heap_bloco_grande')}
        for ab, a in alocs.items():
            if a['type'] == 'private' and not a['classe'] and a.get('cab'):
                fl, bl = struct.unpack_from('<QQ', bytes.fromhex(a['cab']), 0)
                if fl in grandes or bl in grandes:
                    a['classe'] = 'heap_bloco_grande(encadeado)'

    # residencia e fracao de zeros nas alocacoes >= 1 MB
    for ab, a in alocs.items():
        if a['commit'] >= (1 << 20):
            a['resid'] = residentes(h, ab, a['reserva'] if a['reserva'] else a['commit'])
            # amostra de zeros: 64 pedacos de 4 KB
            z = 0; t = 0
            passo = max(PAGE, (a['commit'] // 64) // PAGE * PAGE)
            p = ab
            while p < ab + a['reserva'] and t < 64:
                d = ler(h, p, PAGE)
                if d:
                    t += 1; z += (d.count(0) == len(d))
                p += passo
            a['zeros'] = (z / t) if t else None

    res = dict(pid=pid, heaps=[hex(x) for x in heaps], alocs=[])
    for a in alocs.values():
        a2 = dict(a); a2['ab'] = hex(a['ab']); a2['prots'] = dict(a['prots'])
        res['alocs'].append(a2)
    json.dump(res, open(saida, 'w'), indent=1)

    # resumo
    def gb(x): return '%.3f' % (x / 2**30)
    por_tipo = collections.Counter(); por_prot = collections.Counter(); por_classe = collections.Counter()
    por_tam = collections.Counter(); res_tipo = collections.Counter()
    for a in alocs.values():
        por_tipo[a['type']] += a['commit']
        for p, s in a['prots'].items(): por_prot[(a['type'], p)] += s
        if a['type'] == 'private':
            c = a['classe'].split('(')[0] or 'sem_classe'
            por_classe[c] += a['commit']
            r = a['reserva']
            faixa = ('16MB' if r == 16 << 20 else '<1MB' if r < 1 << 20 else '1-4MB' if r < 4 << 20 else
                     '4-16MB' if r < 16 << 20 else '16-64MB' if r < 64 << 20 else '64-256MB' if r < 256 << 20 else '>=256MB')
            por_tam[faixa] += a['commit']
            if a.get('resid') is not None:
                res_tipo['private_resid'] += a['commit'] * a['resid']
                res_tipo['private_medido'] += a['commit']
    print('== commit por tipo (GB)'); [print(' ', k, gb(v)) for k, v in por_tipo.most_common()]
    print('== commit por tipo/protecao'); [print(' ', k, gb(v)) for k, v in por_prot.most_common(15)]
    print('== privado por classe'); [print(' ', k, gb(v)) for k, v in por_classe.most_common()]
    print('== privado por tamanho da reserva'); [print(' ', k, gb(v)) for k, v in por_tam.most_common()]
    print('== privado residente (>=1MB) %s de %s' % (gb(res_tipo['private_resid']), gb(res_tipo['private_medido'])))
    print('== 40 maiores alocacoes')
    for a in sorted(alocs.values(), key=lambda a: -a['commit'])[:40]:
        print('  %14x %-8s commit %7.1f MB reserva %7.1f MB resid %s zeros %s %s %s %s' % (
            a['ab'], a['type'], a['commit'] / 2**20, a['reserva'] / 2**20,
            None if a.get('resid') is None else '%.2f' % a['resid'],
            None if a.get('zeros') is None else '%.2f' % a['zeros'],
            a['classe'], dict(a['prots']) if len(a['prots']) > 1 else list(a['prots'])[0],
            a['file'][-60:]))
    print('== maiores mapped/image por arquivo')
    pf = collections.Counter()
    for a in alocs.values():
        if a['type'] != 'private': pf[a['file'][-70:]] += a['commit']
    [print('  %8.1f MB %s' % (v / 2**20, k)) for k, v in pf.most_common(25)]


if __name__ == '__main__':
    main()
