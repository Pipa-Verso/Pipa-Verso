"""Item 04: SÓ LEITURA — regiões do chão do Parque (coordenadas locais do Bairro_Parque = mundo − (778, 0, 354)).
fica_beirarua = topo do Piso_quarteiroes do 7b MENOS a faixa original dos prédios (Piso_quarteiroes de antes do 7b, git c0d499665^);
fica_anel     = topo da Calcada_interna do 7b MENOS o anel original. Grava regioes_parque.pkl."""
import sys, pickle, numpy as np
sys.path.insert(0, '.'); from leitor import ler
from shapely.geometry import Polygon
from shapely.ops import unary_union
V = r'C:/Users/USURIO~2/AppData/Local/Temp/claude/9755f735e9a4ba49/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/pre7b/'
def topo(f, para_cima=True):
    P, N, C, T = ler(f); t = np.vstack([x for x in T if len(x)]); a, b, c = P[t[:, 0]], P[t[:, 1]], P[t[:, 2]]
    g = np.cross(b - a, c - a); L = np.linalg.norm(g, axis=1); h = (np.abs(g[:, 1]) > 0.9 * L) & (L > 1e-9)
    return unary_union([Polygon(P[x][:, [0, 2]]).buffer(0) for x in t[h]])
R = {}
for nome in ('Piso_quarteiroes', 'Calcada_interna'):
    velho = topo(V + 'velho_%s.asset' % nome); novo = topo('antes/Bairro_Parque_%s.asset' % nome)
    fica = novo.difference(velho.buffer(0.02)).buffer(-0.05).buffer(0.05)   # sem lascas
    fica = unary_union([p for p in getattr(fica, 'geoms', [fica]) if p.area > 1.0])
    R[nome] = dict(velho=velho, novo=novo, fica=fica)
    print('%-17s original %.0f m2 | 7b %.0f m2 | fica (7b sem o original) %.0f m2 em %d pedaços' % (nome, velho.area, novo.area, fica.area, len(getattr(fica, 'geoms', [fica]))))
pickle.dump(R, open('regioes_parque.pkl', 'wb'))
