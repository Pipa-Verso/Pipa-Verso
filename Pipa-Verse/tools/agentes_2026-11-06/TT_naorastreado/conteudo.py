# -*- coding: utf-8 -*-
"""Perfil do CONTEUDO das familias de blocos privados (so leitura). Agente TT.
Uso: python conteudo.py <pid> <mapa.json>
Para cada familia (reserva MB, protecao) amostra paginas e mede:
 ptr  = fracao de qwords que parecem ponteiros para o proprio heap do processo
 flt  = fracao de dwords que sao floats "normais" (|x| em 1e-4..1e5)
 asc  = fracao de bytes ASCII imprimivel
 ent  = entropia media por pagina (bits/byte)
 zero = paginas zeradas
e procura assinaturas: UnityFS, CAB-, DDS/KTX, RIFF/OggS/FSB5, 'PNG', BC.
"""
import ctypes, ctypes.wintypes as wt, json, sys, collections, struct, math

k32 = ctypes.WinDLL('kernel32', use_last_error=True)
k32.OpenProcess.restype = wt.HANDLE
k32.ReadProcessMemory.argtypes = [wt.HANDLE, ctypes.c_uint64, ctypes.c_void_p, ctypes.c_size_t,
                                  ctypes.POINTER(ctypes.c_size_t)]
PAGE = 4096
ASS = [b'UnityFS', b'CAB-', b'DDS ', b'OggS', b'FSB5', b'RIFF', b'\x89PNG', b'Il2Cpp', b'm_Name',
       b'Assets/', b'.prefab', b'.unity', b'Shader', b'_MainTex', b'UnityEngine']


def ler(h, a, n):
    b = ctypes.create_string_buffer(n); l = ctypes.c_size_t()
    return b.raw[:l.value] if k32.ReadProcessMemory(h, a, b, n, ctypes.byref(l)) else None


def ent(d):
    c = collections.Counter(d); n = len(d)
    return -sum(v / n * math.log2(v / n) for v in c.values())


def main():
    pid = int(sys.argv[1]); d = json.load(open(sys.argv[2]))
    h = k32.OpenProcess(0x410, False, pid)
    lo = min(int(a['ab'], 16) for a in d['alocs'] if a['type'] == 'private' and a['commit'] > 1 << 24)
    hi = max(int(a['ab'], 16) + a['reserva'] for a in d['alocs'] if a['type'] == 'private' and a['commit'] > 1 << 24)
    mods = []
    for a in d['alocs']:
        if a['type'] == 'image':
            mods.append((int(a['ab'], 16), int(a['ab'], 16) + a['reserva'], a['file'].split(chr(92))[-1]))
    mods.sort()
    import bisect
    mbase = [m[0] for m in mods]
    def modde(x):
        i = bisect.bisect_right(mbase, x) - 1
        if i >= 0 and x < mods[i][1]: return mods[i][2]
        return None
    fam = collections.defaultdict(list)
    for a in d['alocs']:
        if a['type'] != 'private' or a['commit'] < 1 << 20: continue
        fam[(int(a['reserva'] / 2**20 + .5), '+'.join(sorted(a['prots'])))].append(a)
    for k, lst in sorted(fam.items(), key=lambda kv: -sum(a['commit'] for a in kv[1]))[:10]:
        st = collections.Counter(); asc = collections.Counter(); np_ = 0
        for a in lst:
            ab = int(a['ab'], 16)
            # amostra 24 paginas comitadas por bloco (pula as nao lidas)
            passo = max(PAGE, a['commit'] // 24 // PAGE * PAGE)
            for p in range(ab, ab + a['commit'], passo):
                pg = ler(h, p, PAGE)
                if not pg: continue
                np_ += 1
                if pg.count(0) == PAGE: st['zero'] += 1; continue
                q = struct.unpack('<512Q', pg)
                st['ptr'] += sum(1 for x in q if lo <= x < hi) / 512
                st['code'] += sum(1 for x in q if 0x7FF000000000 <= x < 0x7FFFFFFFFFFF) / 512
                for x in q:
                    if 0x7FF000000000 <= x < 0x7FFFFFFFFFFF:
                        mn = modde(x)
                        if mn: asc['@' + mn] += 1
                f = struct.unpack('<1024f', pg)
                st['flt'] += sum(1 for x in f if 1e-4 < abs(x) < 1e5) / 1024
                st['asc'] += sum(1 for b in pg if 32 <= b < 127) / PAGE
                st['ent'] += ent(pg)
                st['n'] += 1
                for s in ASS:
                    if s in pg: asc[s.decode('latin1')] += 1
        n = max(1, st['n'])
        print('%-22s blocos %3d commit %6.0f MB | pag %4d zero %.2f ptr %.3f ptrDLL %.3f flt %.2f asc %.2f ent %.2f | %s' % (
            k, len(lst), sum(a['commit'] for a in lst) / 2**20, np_, st['zero'] / max(1, np_),
            st['ptr'] / n, st['code'] / n, st['flt'] / n, st['asc'] / n, st['ent'] / n, dict(asc.most_common(10))))


if __name__ == '__main__':
    main()
