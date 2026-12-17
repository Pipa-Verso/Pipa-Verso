# -*- coding: utf-8 -*-
"""Prova (agente TT): o driver D3D11 (NVIDIA) cobra commit privado na RAM por textura/buffer na GPU?
Cria um device D3D11 proprio (nao toca no jogo), aloca N MB de recursos e mede PrivateUsage do processo.
Uso: python teste_d3d11_copia.py
"""
import ctypes, ctypes.wintypes as wt, time, sys

d3d = ctypes.WinDLL('d3d11'); k32 = ctypes.WinDLL('kernel32'); ps = ctypes.WinDLL('psapi')
k32.GetCurrentProcess.restype = ctypes.c_void_p
ps.GetProcessMemoryInfo.argtypes = [ctypes.c_void_p, ctypes.c_void_p, wt.DWORD]


class PMC(ctypes.Structure):
    _fields_ = [('cb', wt.DWORD), ('PageFaultCount', wt.DWORD)] + [(n, ctypes.c_size_t) for n in (
        'PeakWorkingSetSize', 'WorkingSetSize', 'QuotaPeakPagedPoolUsage', 'QuotaPagedPoolUsage',
        'QuotaPeakNonPagedPoolUsage', 'QuotaNonPagedPoolUsage', 'PagefileUsage', 'PeakPagefileUsage', 'PrivateUsage')]


def mem():
    m = PMC(); m.cb = ctypes.sizeof(m)
    ps.GetProcessMemoryInfo(k32.GetCurrentProcess(), ctypes.byref(m), m.cb)
    return m.PrivateUsage / 2**20, m.WorkingSetSize / 2**20


def vt(obj, i, res, *args):
    tbl = ctypes.cast(obj, ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
    return ctypes.WINFUNCTYPE(res, ctypes.c_void_p, *[ctypes.c_void_p for a in args])(tbl[i])(obj, *args)


dev = ctypes.c_void_p(); ctx = ctypes.c_void_p(); fl = ctypes.c_uint()
hr = d3d.D3D11CreateDevice(None, 1, None, 0, None, 0, 7, ctypes.byref(dev), ctypes.byref(fl), ctypes.byref(ctx))
assert hr == 0, hex(hr & 0xffffffff)


class TD(ctypes.Structure):
    _fields_ = [(n, ctypes.c_uint) for n in ('W', 'H', 'Mip', 'Arr', 'Fmt', 'SC', 'SQ', 'Usage', 'Bind', 'Cpu', 'Misc')]


class BD(ctypes.Structure):
    _fields_ = [(n, ctypes.c_uint) for n in ('Bytes', 'Usage', 'Bind', 'Cpu', 'Misc', 'Stride')]


class SD(ctypes.Structure):
    _fields_ = [('p', ctypes.c_void_p), ('pitch', ctypes.c_uint), ('slice', ctypes.c_uint)]


LADO = 1024; TAM = LADO * LADO * 4
dados = ctypes.create_string_buffer(bytes(range(256)) * (TAM // 256))


def teste(nome, n, cria):
    k32.Sleep(500); p0, w0 = mem(); objs = []
    for i in range(n):
        objs.append(cria())
    vt(ctx, 111, None)  # Flush
    k32.Sleep(2000); p1, w1 = mem()
    for o in objs: vt(o, 2, ctypes.c_ulong)  # Release
    vt(ctx, 111, None); k32.Sleep(2000); p2, w2 = mem()
    mb = n * TAM / 2**20
    print('%-44s %5.0f MB na GPU | commit +%6.0f MB (%.2f x) | WS +%6.0f MB | depois de liberar commit %+.0f MB' % (
        nome, mb, p1 - p0, (p1 - p0) / mb, w1 - w0, p2 - p0))


def tex(usage, comdados, fmt=28, bind=8):
    def f():
        d = TD(LADO, LADO, 1, 1, fmt, 1, 0, usage, bind, 0, 0)
        s = SD(ctypes.cast(dados, ctypes.c_void_p), LADO * 4, 0)
        o = ctypes.c_void_p()
        hr = vt(dev, 5, ctypes.c_long, ctypes.byref(d), ctypes.byref(s) if comdados else None, ctypes.byref(o))
        assert hr == 0, hex(hr & 0xffffffff)
        return o
    return f


def buf(usage):
    def f():
        d = BD(TAM, usage, 1, 0, 0, 0); s = SD(ctypes.cast(dados, ctypes.c_void_p), 0, 0); o = ctypes.c_void_p()
        hr = vt(dev, 3, ctypes.c_long, ctypes.byref(d), ctypes.byref(s), ctypes.byref(o))
        assert hr == 0, hex(hr & 0xffffffff)
        return o
    return f


if __name__ != '__main__':
    import subprocess, os
    objs = [tex(1, True)() for _ in range(256)]; vt(ctx, 111, None); k32.Sleep(2000)
    print('commit com 1 GB de texturas: %.0f MB' % mem()[0])
    d = os.path.dirname(os.path.abspath(__file__))
    subprocess.run([sys.executable, '-I', os.path.join(d, 'mapa_memoria.py'), str(os.getpid()),
                    os.path.join(d, 'medidas', 'mapa_teste_d3d11.json')])
    raise SystemExit
print('device ok, nivel %x, inicio commit %.0f MB WS %.0f MB' % ((fl.value,) + mem()))
N = 256  # 1 GB
teste('Textura RGBA8 1024 DEFAULT com dados', N, tex(0, True))
teste('Textura RGBA8 1024 IMMUTABLE com dados', N, tex(1, True))
teste('Textura RGBA8 1024 DEFAULT sem dados', N, tex(0, False))
teste('Vertex buffer 4 MB DEFAULT com dados', N, buf(0))
teste('Vertex buffer 4 MB IMMUTABLE com dados', N, buf(1))
