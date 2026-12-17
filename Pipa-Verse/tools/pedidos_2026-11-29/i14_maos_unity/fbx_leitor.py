# -*- coding: utf-8 -*-
"""Leitor de FBX binário (sem Blender, sem Unity): nós Model, conexões, takes (AnimStack) e curvas.
Avalia a transformação global de cada nó num instante de um take. Usado para converter as 8 animações do item 14
(Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.fbx) no formato pose_*.json do PoseCalculadaGenies."""
import struct, zlib
import numpy as np

TICKS = 46186158000.0


def _ler_props(b, o, n):
    props = []
    for _ in range(n):
        t = chr(b[o]); o += 1
        if t == 'Y': props.append(struct.unpack_from('<h', b, o)[0]); o += 2
        elif t == 'C': props.append(b[o] != 0); o += 1
        elif t == 'I': props.append(struct.unpack_from('<i', b, o)[0]); o += 4
        elif t == 'F': props.append(struct.unpack_from('<f', b, o)[0]); o += 4
        elif t == 'D': props.append(struct.unpack_from('<d', b, o)[0]); o += 8
        elif t == 'L': props.append(struct.unpack_from('<q', b, o)[0]); o += 8
        elif t in 'fdlib':
            ln, enc, cl = struct.unpack_from('<III', b, o); o += 12
            raw = b[o:o + cl]; o += cl
            if enc == 1: raw = zlib.decompress(raw)
            dt = {'f': '<f4', 'd': '<f8', 'l': '<i8', 'i': '<i4', 'b': 'u1'}[t]
            props.append(np.frombuffer(raw, dtype=dt, count=ln))
        elif t in 'SR':
            ln = struct.unpack_from('<I', b, o)[0]; o += 4
            v = b[o:o + ln]; o += ln
            props.append(v.decode('utf-8', 'replace') if t == 'S' else v)
        else:
            raise ValueError('tipo ' + t)
    return props, o


class No:
    __slots__ = ('nome', 'props', 'filhos')

    def __init__(self, nome, props, filhos):
        self.nome, self.props, self.filhos = nome, props, filhos

    def filho(self, nome):
        for f in self.filhos:
            if f.nome == nome: return f
        return None


def _ler_no(b, o, v75):
    if v75:
        fim, np_, pl = struct.unpack_from('<QQQ', b, o); o += 24
    else:
        fim, np_, pl = struct.unpack_from('<III', b, o); o += 12
    nl = b[o]; o += 1
    if fim == 0: return None, o
    nome = b[o:o + nl].decode('ascii', 'replace'); o += nl
    props, o2 = _ler_props(b, o, np_)
    o = o + pl
    filhos = []
    nulo = 25 if v75 else 13
    while o < fim - nulo or (o < fim and fim - o > nulo):
        f, o = _ler_no(b, o, v75)
        if f is None: break
        filhos.append(f)
    return No(nome, props, filhos), fim


def ler(caminho):
    b = open(caminho, 'rb').read()
    assert b[:20] == b'Kaydara FBX Binary  '
    ver = struct.unpack_from('<I', b, 23)[0]
    v75 = ver >= 7500
    o = 27; raiz = []
    while o < len(b):
        n, o2 = _ler_no(b, o, v75)
        if n is None: break
        raiz.append(n); o = o2
    return ver, raiz


def props70(no):
    d = {}
    p = no.filho('Properties70')
    if p is None: return d
    for r in p.filhos:
        if r.nome == 'P': d[r.props[0]] = r.props[4:]
    return d


def nome_obj(s):
    return s.split('\x00')[0]


def Rx(a):
    c, s = np.cos(a), np.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])


def Ry(a):
    c, s = np.cos(a), np.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def Rz(a):
    c, s = np.cos(a), np.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def euler(v, ordem=0):
    x, y, z = np.radians(v)
    # FBX eEulerXYZ (0): R = Rz·Ry·Rx (X primeiro). Outras ordens não aparecem no export do Blender.
    assert ordem == 0, 'RotationOrder %s' % ordem
    return Rz(z) @ Ry(y) @ Rx(x)


class Cena:
    def __init__(self, caminho):
        self.versao, raiz = ler(caminho)
        top = {n.nome: n for n in raiz}
        self.gs = props70(top['GlobalSettings'])
        objs = top['Objects'].filhos
        self.modelos = {}; self.curvas = {}; self.cnodes = {}; self.stacks = {}; self.layers = {}
        self.poses = []
        for n in objs:
            i = n.props[0]
            if n.nome == 'Model': self.modelos[i] = (nome_obj(n.props[1]), props70(n), n.props[2])
            elif n.nome == 'AnimationCurve':
                kt = n.filho('KeyTime').props[0]; kv = n.filho('KeyValueFloat').props[0]
                self.curvas[i] = (np.array(kt, dtype=np.int64), np.array(kv, dtype=np.float64))
            elif n.nome == 'AnimationCurveNode': self.cnodes[i] = (nome_obj(n.props[1]), props70(n))
            elif n.nome == 'AnimationStack': self.stacks[i] = (nome_obj(n.props[1]), props70(n))
            elif n.nome == 'AnimationLayer': self.layers[i] = nome_obj(n.props[1])
            elif n.nome == 'Pose': self.poses.append(n)
        self.pai = {}; self.cn_de_modelo = {}; self.curva_de_cn = {}; self.layer_de_stack = {}; self.cn_de_layer = {}
        for c in top['Connections'].filhos:
            tipo, a, bb = c.props[0], c.props[1], c.props[2]
            if a in self.modelos and bb in self.modelos and tipo == 'OO': self.pai[a] = bb
            elif a in self.cnodes and bb in self.modelos and tipo == 'OP': self.cn_de_modelo.setdefault(bb, {})[a] = c.props[3]
            elif a in self.curvas and bb in self.cnodes and tipo == 'OP': self.curva_de_cn.setdefault(bb, {})[c.props[3]] = a
            elif a in self.layers and bb in self.stacks: self.layer_de_stack.setdefault(bb, []).append(a)
            elif a in self.cnodes and bb in self.layers: self.cn_de_layer.setdefault(bb, set()).add(a)
        self.por_nome = {}
        for i, (nm, _, _) in self.modelos.items(): self.por_nome.setdefault(nm, i)

    def takes(self):
        r = {}
        for i, (nm, p) in self.stacks.items():
            a = p.get('LocalStart', [0])[-1]; b = p.get('LocalStop', [0])[-1]
            r[nm] = (i, a, b)
        return r

    def _canal(self, mid, stack, prop):
        """Valores (x,y,z) do canal 'Lcl Translation/Rotation/Scaling' no take: função t(ticks) -> vetor ou None."""
        cns = self.cn_de_modelo.get(mid, {})
        validos = set()
        for l in self.layer_de_stack.get(stack, []): validos |= self.cn_de_layer.get(l, set())
        for cn, pn in cns.items():
            if pn != prop or cn not in validos: continue
            curvas = self.curva_de_cn.get(cn, {}); dfl = self.cnodes[cn][1]
            eixos = []
            for k in ('d|X', 'd|Y', 'd|Z'):
                if k in curvas: eixos.append(self.curvas[curvas[k]])
                else: eixos.append(float(dfl.get(k, [0.0])[-1]))
            return eixos
        return None

    @staticmethod
    def _aval(eixos, t):
        v = []
        for e in eixos:
            if isinstance(e, float): v.append(e); continue
            kt, kv = e
            v.append(float(np.interp(t, kt.astype(np.float64), kv)))
        return v

    def local(self, mid, stack, t):
        nm, p, _ = self.modelos[mid]
        T = list(p.get('Lcl Translation', [0, 0, 0])); R = list(p.get('Lcl Rotation', [0, 0, 0])); S = list(p.get('Lcl Scaling', [1, 1, 1]))
        if stack is not None:
            for prop, alvo in (('Lcl Translation', 'T'), ('Lcl Rotation', 'R'), ('Lcl Scaling', 'S')):
                e = self._canal(mid, stack, prop)
                if e is not None:
                    v = self._aval(e, t)
                    if alvo == 'T': T = v
                    elif alvo == 'R': R = v
                    else: S = v
        pre = p.get('PreRotation'); post = p.get('PostRotation')
        ordem = int(p.get('RotationOrder', [0])[-1]) if 'RotationOrder' in p else 0
        Rm = euler(R, ordem)
        if pre is not None: Rm = euler(pre) @ Rm
        if post is not None: Rm = Rm @ euler(post).T
        M = np.eye(4); M[:3, :3] = Rm @ np.diag(S); M[:3, 3] = T
        return M

    def globais(self, stack, t):
        cache = {}

        def g(mid):
            if mid in cache: return cache[mid]
            L = self.local(mid, stack, t)
            pm = self.pai.get(mid)
            G = g(pm) @ L if pm is not None else L
            cache[mid] = G
            return G
        for mid in self.modelos: g(mid)
        return {self.modelos[m][0]: G for m, G in cache.items()}
