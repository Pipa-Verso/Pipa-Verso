# t09: utilitário — carrega o pkl do ler_cena.py e dá caminho/matriz de mundo de cada Transform.
import pickle, numpy as np
from ler_cena import quat_mat

class Arvore:
    def __init__(self, pkl):
        d = pickle.load(open(pkl, 'rb'))
        self.gos, self.trs, self.mfs, self.mrs, self.pis = d['gos'], d['trs'], d['mfs'], d['mrs'], d['pis']
        self.tr_de_go = {t['go']: tid for tid, t in self.trs.items() if not t['stripped']}
        self.filhos = {}
        for tid, t in self.trs.items():
            if t['stripped']: continue
            self.filhos.setdefault(t['pai'], []).append(tid)
        self._M = {}

    def local(self, tid):
        t = self.trs[tid]
        M = np.eye(4); R = quat_mat(*t['r']); M[:3, :3] = R * np.array(t['s'])[None, :]; M[:3, 3] = t['p']
        return M

    def mundo(self, tid):
        if tid in self._M: return self._M[tid]
        t = self.trs.get(tid)
        if t is None or t['stripped']: return np.eye(4)
        M = self.local(tid)
        if t['pai'] != 0: M = self.mundo(t['pai']) @ M
        self._M[tid] = M
        return M

    def nome(self, tid):
        t = self.trs[tid]
        return self.gos.get(t['go'], {}).get('nome', '?') if not t['stripped'] else '<prefab>'

    def caminho(self, tid):
        p = []
        while tid and tid in self.trs and not self.trs[tid]['stripped']:
            p.append(self.nome(tid)); tid = self.trs[tid]['pai']
        return '/'.join(reversed(p))

    def ativo(self, tid):
        while tid and tid in self.trs and not self.trs[tid]['stripped']:
            if not self.gos.get(self.trs[tid]['go'], {}).get('ativo', True): return False
            tid = self.trs[tid]['pai']
        return True

    def descendentes(self, tid):
        pilha = [tid]
        while pilha:
            x = pilha.pop(); yield x
            pilha.extend(self.filhos.get(x, []))

    def por_caminho(self, cam):
        for tid in self.trs:
            if not self.trs[tid]['stripped'] and self.caminho(tid) == cam: return tid
        return None
