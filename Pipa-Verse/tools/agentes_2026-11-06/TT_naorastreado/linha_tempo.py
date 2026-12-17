# -*- coding: utf-8 -*-
"""Agente TT: linha do tempo do commit privado por familia de blocos (so VirtualQueryEx, leitura).
Uso: python linha_tempo.py <pid> <saida.csv> [intervalo_s]"""
import ctypes, ctypes.wintypes as wt, sys, time, collections
k32 = ctypes.WinDLL('kernel32', use_last_error=True); k32.OpenProcess.restype = wt.HANDLE
class MBI(ctypes.Structure):
    _fields_ = [('B', ctypes.c_uint64), ('AB', ctypes.c_uint64), ('AP', wt.DWORD), ('P', wt.WORD), ('_a', wt.WORD),
                ('S', ctypes.c_uint64), ('St', wt.DWORD), ('Pr', wt.DWORD), ('T', wt.DWORD), ('_b', wt.DWORD)]
k32.VirtualQueryEx.argtypes = [wt.HANDLE, ctypes.c_uint64, ctypes.POINTER(MBI), ctypes.c_size_t]
pid = int(sys.argv[1]); out = open(sys.argv[2], 'a'); dt = float(sys.argv[3]) if len(sys.argv) > 3 else 5
h = k32.OpenProcess(0x400, False, pid)
FAM = ['p32RW', 'p512', 'p5', 'pWC', 'p16NA', 'p16RW', 'outros_priv']
out.write('hora,' + ','.join(FAM) + ',total_priv_MB\n'); out.flush()
while True:
    m = MBI(); a = 0; alo = collections.defaultdict(lambda: [0, 0, set()])
    while a < 0x7FFFFFFF0000 and k32.VirtualQueryEx(h, a, ctypes.byref(m), ctypes.sizeof(m)):
        if m.T == 0x20000:
            x = alo[m.AB]; x[1] += m.S
            if m.St == 0x1000: x[0] += m.S; x[2].add(m.Pr)
        a = m.B + m.S
    if not alo: break
    s = collections.Counter()
    for c, r, pr in alo.values():
        R = r / 2**20
        k = ('pWC' if any(p & 0x400 for p in pr) else 'p512' if 400 < R <= 520 else 'p32RW' if 30 < R <= 33
             else 'p16NA' if (15 < R <= 17 and 1 in pr) else 'p16RW' if 15 < R <= 17 else 'p5' if 4.2 < R <= 6 else 'outros_priv')
        s[k] += c
    out.write(time.strftime('%H:%M:%S') + ',' + ','.join('%.0f' % (s[f] / 2**20) for f in FAM) + ',%.0f\n' % (sum(s.values()) / 2**20))
    out.flush(); time.sleep(dt)
