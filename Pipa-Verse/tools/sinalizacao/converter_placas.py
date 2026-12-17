# -*- coding: utf-8 -*-
"""
Pipa Verse — conversão do catálogo de placas de trânsito (BIM/AutoCAD, Seabra sinC)
em placas individuais .obj/.mtl + folhas de catálogo + indice.json.

Só Python (sem Blender, sem Unity). Etapas:
  1) DWG -> DXF R2000 com o ODA File Converter (no R2000 os 3DSOLID ficam em SAT texto).
  2) Cada 3DSOLID (e INSERT que não seja o selo) -> malha triangulada com cor ACI.
     Tesselador próprio (sat_malha.py), porque o ezdxf ignora faces cilíndricas
     e faces planas limitadas por círculos.
     Resultado guardado em cache (placas/_cache/<arquivo>.pkl) para as etapas seguintes.
  3) Agrupa peças que se tocam (caixas com folga de 30 mm) -> uma placa por grupo.
  4) Exporta cada placa: metros, Z para cima, frente para -Y, origem no pé do poste.
  5) Folhas de catálogo (matplotlib, vista de frente com faces preenchidas).
  6) indice.json.

Uso:
  python converter_placas.py                 # tudo, os 4 arquivos
  python converter_placas.py Reg Adv         # só alguns
  python converter_placas.py --etapa cache   # só gera o cache (passo pesado)
  python converter_placas.py --etapa saida   # só exporta/cataloga a partir do cache

Atenção à memória: um arquivo por vez; confira RAM livre (>= 3 GB) antes do Urbana.
"""
import os
import sys
import json
import math
import pickle
import subprocess
import time

import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
from sat_malha import Solido  # noqa: E402

RAIZ = os.path.abspath(os.path.join(AQUI, '..', '..'))
BASE = os.path.join(RAIZ, 'cenarios', 'Sinalização de transito')
DWG_DIR = os.path.join(BASE, 'Sinalização vertical em BIM')
DXF_DIR = os.path.join(BASE, 'convertido_dxf_r2000')
SAIDA = os.path.join(BASE, 'placas')
CACHE = os.path.join(SAIDA, '_cache')
CATALOGO = os.path.join(BASE, 'catalogo')
ODA = r'C:\Users\Usuário\Downloads\oda_converter_extraido\ODAFileConverter.exe'

ARQUIVOS = ['Reg', 'Adv', 'Urbana', 'Rodovia']
CAMADA_SELO = 'Seabra Soluções Inteligentes_sinC'
BLOCOS_IGNORADOS = {'Selo_Seabra'}
FOLGA = 0.030   # 30 mm de folga para juntar peças da mesma placa (unidades do desenho = metros)


# ----------------------------------------------------------------------------- utilidades
def ram_livre_gb():
    try:
        out = subprocess.run(['powershell', '-NoProfile', '-Command',
                              '(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory'],
                             capture_output=True, text=True).stdout
        return int(out.strip()) / 1024 / 1024
    except Exception:
        return -1


def memoria_processo_mb():
    """Pico de memória deste processo (Windows)."""
    try:
        import ctypes
        from ctypes import wintypes

        class PMC(ctypes.Structure):
            _fields_ = [('cb', wintypes.DWORD), ('PageFaultCount', wintypes.DWORD),
                        ('PeakWorkingSetSize', ctypes.c_size_t), ('WorkingSetSize', ctypes.c_size_t),
                        ('QuotaPeakPagedPoolUsage', ctypes.c_size_t), ('QuotaPagedPoolUsage', ctypes.c_size_t),
                        ('QuotaPeakNonPagedPoolUsage', ctypes.c_size_t), ('QuotaNonPagedPoolUsage', ctypes.c_size_t),
                        ('PagefileUsage', ctypes.c_size_t), ('PeakPagefileUsage', ctypes.c_size_t)]
        pmc = PMC(); pmc.cb = ctypes.sizeof(PMC)
        ctypes.windll.kernel32.GetCurrentProcess.restype = ctypes.c_void_p
        ctypes.windll.psapi.GetProcessMemoryInfo.argtypes = [ctypes.c_void_p, ctypes.c_void_p, wintypes.DWORD]
        h = ctypes.windll.kernel32.GetCurrentProcess()
        ctypes.windll.psapi.GetProcessMemoryInfo(h, ctypes.byref(pmc), pmc.cb)
        return pmc.WorkingSetSize / 1e6, pmc.PeakWorkingSetSize / 1e6
    except Exception:
        return -1, -1


# ----------------------------------------------------------------------------- etapa 1
def converter_dwg(nome):
    dxf = os.path.join(DXF_DIR, 'Placas sinC 3D_%s.dxf' % nome)
    if os.path.exists(dxf):
        return dxf
    os.makedirs(DXF_DIR, exist_ok=True)
    subprocess.run([ODA, DWG_DIR, DXF_DIR, 'ACAD2000', 'DXF', '0', '1',
                    'Placas sinC 3D_%s.DWG' % nome], check=True)
    return dxf


# ----------------------------------------------------------------------------- etapa 2
def _malha_de_sat(sat, matriz=None):
    s = Solido(sat)
    partes = s.malha()
    if matriz is not None:
        partes = [(np.asarray(list(matriz.transform_vertices(V))), F, c) for V, F, c in partes]
        # matriz espelhada (escala negativa) inverte a orientação dos triângulos
        if np.linalg.det(np.array([list(r)[:3] for r in matriz.rows()][:3])) < 0:
            partes = [(V, F[:, ::-1], c) for V, F, c in partes]
    return partes, s.avisos


def gerar_cache(nome):
    import ezdxf
    dxf = converter_dwg(nome)
    print('[%s] lendo %s (RAM livre %.1f GB)' % (nome, os.path.basename(dxf), ram_livre_gb()))
    t0 = time.time()
    doc = ezdxf.readfile(dxf)
    print('[%s] lido em %.0f s, memória %.0f MB' % (nome, time.time() - t0, memoria_processo_mb()[0]))
    cor_camada = {l.dxf.name: l.dxf.color for l in doc.layers}
    msp = doc.modelspace()

    def resolve(aci, camada, aci_bloco=None):
        if aci == 0 and aci_bloco is not None:
            aci = aci_bloco
        if aci in (0, 256, None):
            aci = abs(cor_camada.get(camada, 7))
        return aci

    pecas = []          # cada peça: dict(V, F, aci por triângulo, origem)
    avisos = {}
    n_ign = {'selo': 0, 'hatch': 0, 'outros': 0}

    def adiciona(partes, aci_ent, origem):
        Vs, Fs, As = [], [], []
        off = 0
        for V, F, c in partes:
            Vs.append(V); Fs.append(F + off); off += len(V)
            As.append(np.full(len(F), c if c is not None else aci_ent, dtype=np.int16))
        if not Vs:
            return False
        pecas.append(dict(V=np.vstack(Vs).astype(np.float64), F=np.vstack(Fs).astype(np.int32),
                          A=np.concatenate(As), origem=origem))
        return True

    vazios = 0
    for e in msp:
        tipo = e.dxftype()
        if e.dxf.layer == CAMADA_SELO:
            n_ign['selo'] += 1; continue
        if tipo in ('3DSOLID', 'REGION', 'SURFACE', 'BODY'):
            aci = resolve(e.dxf.color, e.dxf.layer)
            partes, av = _malha_de_sat(e.sat)
            for a in av:
                avisos[a] = avisos.get(a, 0) + 1
            if not adiciona(partes, aci, '%s %s' % (tipo, e.dxf.handle)):
                vazios += 1
        elif tipo == 'INSERT':
            if e.dxf.name in BLOCOS_IGNORADOS:
                n_ign['selo'] += 1; continue
            m = e.matrix44()
            aci_ins = resolve(e.dxf.color, e.dxf.layer)
            for be in doc.blocks[e.dxf.name]:
                if be.dxftype() not in ('3DSOLID', 'REGION', 'SURFACE', 'BODY'):
                    continue
                aci = resolve(be.dxf.color, be.dxf.layer, aci_ins)
                partes, av = _malha_de_sat(be.sat, m)
                for a in av:
                    avisos[a] = avisos.get(a, 0) + 1
                if not adiciona(partes, aci, 'INSERT %s/%s %s' % (e.dxf.name, be.dxftype(), e.dxf.handle)):
                    vazios += 1
        elif tipo == 'HATCH':
            n_ign['hatch'] += 1
        else:
            n_ign['outros'] += 1
    mem = memoria_processo_mb()
    del doc
    os.makedirs(CACHE, exist_ok=True)
    with open(os.path.join(CACHE, nome + '.pkl'), 'wb') as f:
        pickle.dump(dict(pecas=pecas, avisos=avisos, ignorados=n_ign, vazios=vazios), f)
    print('[%s] %d peças, %d sem malha, ignorados %s, avisos %s, memória pico %.0f MB, %.0f s'
          % (nome, len(pecas), vazios, n_ign, avisos, mem[1], time.time() - t0))


# ----------------------------------------------------------------------------- etapa 3
def agrupar(pecas, folga=FOLGA):
    """União das peças cujas caixas se tocam (com folga). Retorna lista de listas de índices."""
    B = np.array([np.r_[p['V'].min(0), p['V'].max(0)] for p in pecas])
    n = len(B)
    pai = list(range(n))

    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]; i = pai[i]
        return i
    for i in range(n):
        toca = np.all(B[i, :3] - folga <= B[:, 3:], axis=1) & np.all(B[:, :3] <= B[i, 3:] + folga, axis=1)
        for j in np.nonzero(toca)[0]:
            a, b = raiz(i), raiz(int(j))
            if a != b:
                pai[a] = b
    grupos = {}
    for i in range(n):
        grupos.setdefault(raiz(i), []).append(i)
    return list(grupos.values())


def poste_do_grupo(pecas, idx):
    """Peça vertical mais alta e fina (o poste). Retorna (índice, centro xy) ou (None, None)."""
    melhor = None
    for i in idx:
        V = pecas[i]['V']; s = V.max(0) - V.min(0)
        if s[2] > 1.0 and s[0] < 0.2 and s[1] < 0.2:
            if melhor is None or s[2] > melhor[1]:
                melhor = (i, s[2])
    if melhor is None:
        return None, None
    # placas com 2 ou 3 postes: origem no meio entre os postes (mesma altura do mais alto ±0,5 m)
    centros = []
    for i in idx:
        V = pecas[i]['V']; s = V.max(0) - V.min(0)
        if s[2] > melhor[1] - 0.5 and s[0] < 0.2 and s[1] < 0.2:
            centros.append((V.min(0)[:2] + V.max(0)[:2]) / 2)
    return melhor[0], np.mean(centros, axis=0)


def montar_placa(pecas, idx):
    """Junta as peças do grupo, coloca origem no pé do poste, frente para -Y, em metros."""
    Vs, Fs, As = [], [], []
    off = 0
    for i in idx:
        p = pecas[i]
        Vs.append(p['V']); Fs.append(p['F'] + off); As.append(p['A']); off += len(p['V'])
    V = np.vstack(Vs); F = np.vstack(Fs); A = np.concatenate(As)
    ip, centro = poste_do_grupo(pecas, idx)
    if centro is None:
        centro = (V.min(0)[:2] + V.max(0)[:2]) / 2
    zmin = V[:, 2].min()
    V = V - np.array([centro[0], centro[1], zmin])
    # frente: as peças da placa (fora do poste/sapata) ficam do lado da face.
    # O desenho já tem a frente em -Y; se a placa estiver do lado +Y do poste, gira 180°.
    outros = [i for i in idx if i != ip and pecas[i]['V'][:, 2].min() - zmin > 0.6]
    girado = False
    if ip is not None and outros:
        ym = np.mean([pecas[i]['V'][:, 1].mean() for i in outros]) - centro[1]
        if ym > 0.005:
            V = V * np.array([-1, -1, 1]); girado = True
    # base da placa: menor z das peças que não tocam o chão (o poste e a sapata tocam)
    soltas = [i for i in idx if pecas[i]['V'][:, 2].min() - zmin > 0.3]
    z_placa = (min(pecas[i]['V'][:, 2].min() for i in soltas) - zmin) if soltas else 0.0
    return V, F, A, ip is not None, girado, float(z_placa)


def soldar(V, F, A):
    """Funde vértices repetidos (mesma posição e mesma cor) para reduzir a contagem."""
    chave = np.round(V, 6)
    novoV, novoF = [], np.empty_like(F)
    mapa = {}
    for t in range(len(F)):
        for k in range(3):
            v = F[t, k]
            ck = (chave[v, 0], chave[v, 1], chave[v, 2], int(A[t]))
            j = mapa.get(ck)
            if j is None:
                j = len(novoV); mapa[ck] = j; novoV.append(V[v])
            novoF[t, k] = j
    ok = (novoF[:, 0] != novoF[:, 1]) & (novoF[:, 1] != novoF[:, 2]) & (novoF[:, 0] != novoF[:, 2])
    return np.array(novoV), novoF[ok], A[ok]


def aci_rgb(aci):
    from ezdxf.colors import aci2rgb
    try:
        r, g, b = aci2rgb(int(aci))
    except Exception:
        r, g, b = 200, 200, 200
    return r / 255.0, g / 255.0, b / 255.0


def escrever_obj(caminho, V, F, A, titulo):
    base = os.path.splitext(os.path.basename(caminho))[0]
    mtl = base + '.mtl'
    cores = sorted(set(int(a) for a in A))
    with open(os.path.join(os.path.dirname(caminho), mtl), 'w', encoding='utf-8') as f:
        f.write('# cores ACI do desenho original (Seabra sinC)\n')
        for c in cores:
            r, g, b = aci_rgb(c)
            f.write('newmtl aci_%d\nKd %.4f %.4f %.4f\nKa 0 0 0\nKs 0.05 0.05 0.05\nNs 20\nd 1\nillum 2\n\n' % (c, r, g, b))
    with open(caminho, 'w', encoding='utf-8') as f:
        f.write('# %s\n# metros, Z para cima, frente para -Y, origem no pé do poste (chão)\n' % titulo)
        f.write('mtllib %s\no %s\n' % (mtl, base))
        f.write(''.join('v %.5f %.5f %.5f\n' % tuple(v) for v in V))
        for c in cores:
            f.write('usemtl aci_%d\n' % c)
            sel = F[A == c] + 1
            f.write(''.join('f %d %d %d\n' % tuple(t) for t in sel))


def desenhar_frente(ax, V, F, A, titulo):
    """Projeção de frente (olhando de -Y para +Y): x na horizontal, z na vertical."""
    from matplotlib.collections import PolyCollection
    tri = V[F]
    n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
    vis = n[:, 1] < -1e-12           # só faces viradas para a câmera
    if vis.sum() == 0:
        vis = np.ones(len(F), bool)
    tri = tri[vis]; cores = A[vis]
    ordem = np.argsort(-tri[:, :, 1].mean(1))   # do fundo (y maior) para a frente
    tri = tri[ordem]; cores = cores[ordem]
    pc = PolyCollection(tri[:, :, [0, 2]], facecolors=[aci_rgb(c) for c in cores],
                        edgecolors='none', antialiaseds=False)
    ax.add_collection(pc)
    mn, mx = V.min(0), V.max(0)
    ax.set_xlim(mn[0] - 0.05, mx[0] + 0.05); ax.set_ylim(mn[2] - 0.02, mx[2] + 0.05)
    ax.set_aspect('equal'); ax.set_facecolor('#8fb3c9')
    ax.set_xticks([]); ax.set_yticks([])
    ax.set_title(titulo, fontsize=8)


def desenhar_placa_zoom(ax, V, F, A, titulo, zmin_placa):
    """Igual ao anterior, mas recortando só a parte de cima (a placa) para ver o símbolo."""
    desenhar_frente(ax, V, F, A, titulo)
    sel = V[:, 2] >= zmin_placa
    if sel.any():
        mn, mx = V[sel].min(0), V[sel].max(0)
        m = 0.03
        ax.set_xlim(mn[0] - m, mx[0] + m); ax.set_ylim(mn[2] - m, mx[2] + m)


def identificacoes():
    caminho = os.path.join(AQUI, 'identificacao.json')
    if os.path.exists(caminho):
        with open(caminho, encoding='utf-8') as f:
            return json.load(f)
    return {}


def slug(txt):
    import unicodedata
    t = unicodedata.normalize('NFKD', txt).encode('ascii', 'ignore').decode()
    t = ''.join(c if c.isalnum() or c in '-_' else '_' for c in t.replace(' ', '_'))
    while '__' in t:
        t = t.replace('__', '_')
    return t.strip('_')


def gerar_saida(nome):
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    with open(os.path.join(CACHE, nome + '.pkl'), 'rb') as f:
        dados = pickle.load(f)
    pecas = dados['pecas']
    grupos = agrupar(pecas)
    # descarta grupos que não são placas: sem nada acima de 1 m (legendas, restos soltos)
    info = []
    descartes = []
    for g in grupos:
        V = np.vstack([pecas[i]['V'] for i in g])
        mn, mx = V.min(0), V.max(0)
        if mx[2] - mn[2] < 0.3 or (mx - mn).max() > 30:
            descartes.append((len(g), mn.round(2).tolist(), mx.round(2).tolist())); continue
        info.append((float((mn[1] + mx[1]) / 2), float(mn[0]), g))
    # ordena por fileira (y) e depois por x
    info.sort(key=lambda t: (round(t[0]), t[1]))
    ident = identificacoes().get(nome, {})
    pasta = os.path.join(SAIDA, nome)
    os.makedirs(pasta, exist_ok=True)
    for arq in os.listdir(pasta):            # limpa saída anterior deste arquivo
        if arq.endswith(('.obj', '.mtl')):
            os.remove(os.path.join(pasta, arq))
    registros = []
    placas = []
    for k, (_, _, g) in enumerate(info, 1):
        pid = '%s_%03d' % (nome, k)
        idn = ident.get(pid, {})
        if idn.get('descartar'):                 # propaganda do fabricante, legendas etc.
            descartes.append((pid, idn.get('observacao', '')))
            continue
        if idn.get('so_origem'):                 # ex.: manter só a estrutura do semi-pórtico
            g = [i for i in g if pecas[i]['origem'].startswith(idn['so_origem'])]
        V, F, A, tem_poste, girado, z_placa = montar_placa(pecas, g)
        V, F, A = soldar(V, F, A)
        codigo = idn.get('codigo') or pid
        nome_placa = idn.get('nome') or idn.get('descricao') or 'não identificada'
        base = slug('%s_%s' % (codigo, nome_placa)) if idn.get('codigo') else pid
        if any(r['arquivo_obj'].endswith('/' + base + '.obj') for r in registros):
            base = base + '_' + pid       # mesmo código repetido no arquivo
        caminho = os.path.join(pasta, base + '.obj')
        escrever_obj(caminho, V, F, A, '%s — %s (%s)' % (codigo, nome_placa, pid))
        # largura da placa: maior largura em x acima de 1,2 m (ignora poste)
        alto = V[V[:, 2] >= z_placa - 1e-6]
        larg = float(alto[:, 0].max() - alto[:, 0].min()) if len(alto) else float(V[:, 0].ptp())
        registros.append(dict(id=pid, codigo=codigo, nome=nome_placa, arquivo_obj='%s/%s.obj' % (nome, base),
                              grupo=nome, altura_total_m=round(float(V[:, 2].max()), 3),
                              altura_base_placa_m=round(z_placa, 3),
                              largura_placa_m=round(larg, 3), n_vertices=int(len(V)),
                              n_triangulos=int(len(F)), tem_poste=bool(tem_poste),
                              girado_180=bool(girado), n_pecas=len(g),
                              identificada=bool(idn.get('codigo')),
                              observacao=idn.get('observacao', '')))
        placas.append((pid, codigo, nome_placa, V, F, A, z_placa))
    # folhas de catálogo: 2 versões (inteira com poste e zoom na placa)
    os.makedirs(CATALOGO, exist_ok=True)
    for arq in os.listdir(CATALOGO):         # remove folhas antigas deste arquivo
        if arq.startswith(nome + '_') and arq.endswith('.png'):
            os.remove(os.path.join(CATALOGO, arq))
    por_folha = 24
    for parte in range(0, len(placas), por_folha):
        lote = placas[parte:parte + por_folha]
        cols = 6; lin = int(math.ceil(len(lote) / cols))
        for modo in ('zoom', 'inteira'):
            fig, axs = plt.subplots(lin, cols, figsize=(cols * 3, lin * 3.4), dpi=110)
            axs = np.atleast_1d(axs).ravel()
            for ax in axs[len(lote):]:
                ax.axis('off')
            for ax, (pid, cod, nm, V, F, A, zp) in zip(axs, lote):
                tit = pid if cod == pid else '%s\n%s' % (pid, cod + ' ' + nm[:28])
                if modo == 'zoom':
                    desenhar_placa_zoom(ax, V, F, A, tit, zp)
                else:
                    desenhar_frente(ax, V, F, A, tit)
            fig.suptitle('Placas %s — %s (folha %d)' % (nome, 'placas' if modo == 'zoom' else 'com poste',
                                                       parte // por_folha + 1))
            fig.tight_layout()
            fig.savefig(os.path.join(CATALOGO, '%s_%s_%02d.png' % (nome, modo, parte // por_folha + 1)))
            plt.close(fig)
    print('[%s] %d placas, %d grupos descartados %s' % (nome, len(placas), len(descartes), descartes[:10]))
    return registros, descartes


def escrever_indice(todos):
    with open(os.path.join(SAIDA, 'indice.json'), 'w', encoding='utf-8') as f:
        json.dump(todos, f, ensure_ascii=False, indent=1)


if __name__ == '__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    etapa = 'tudo'
    if '--etapa' in sys.argv:
        etapa = sys.argv[sys.argv.index('--etapa') + 1]
        args = [a for a in args if a != etapa]
    nomes = args or ARQUIVOS
    for n in nomes:
        if etapa in ('tudo', 'cache'):
            gerar_cache(n)
    if etapa in ('tudo', 'saida'):
        # índice reúne o que já existe + o que foi refeito agora
        caminho_idx = os.path.join(SAIDA, 'indice.json')
        todos = []
        if os.path.exists(caminho_idx):
            with open(caminho_idx, encoding='utf-8') as f:
                todos = [r for r in json.load(f) if r['grupo'] not in nomes]
        for n in nomes:
            if os.path.exists(os.path.join(CACHE, n + '.pkl')):
                regs, _ = gerar_saida(n)
                todos += regs
        todos.sort(key=lambda r: (ARQUIVOS.index(r['grupo']), r['id']))
        escrever_indice(todos)
