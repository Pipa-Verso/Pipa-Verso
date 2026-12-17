"""Item 04 (02/12/2026) — as calçadas boas do Parque são RECORTE do piso aprovado do 7b (antes/Bairro_Parque_Piso_quarteiroes.asset e
antes/Bairro_Parque_Calcada_interna.asset, as malhas que estavam na cena antes do item 04): o buffer de vértices é copiado BYTE A BYTE
(nenhum vértice novo, nenhum movido) e só o índice muda — fica todo triângulo (topo e parede) cujo centro NÃO está na faixa dos prédios /
anel da cerca originais (os que o gerador do Parque fez de cabeça para baixo = o azul; polígono das malhas de antes do 7b, git c0d499665^).
A borda nova (calçada → grama) ganha a saia de meio-fio em runtime pelo sistema que já existe, Mundo/CorrecaoCalcadas.cs (objetos com
nome começando por "Calcadas"), por isso os objetos se chamam Calcadas_Parque_*.
Saída: novos/Bairro_Parque_Calcada_beirarua.asset, novos/Bairro_Parque_Calcada_anel_rua.asset (mesmo guid de antes, .meta mantido)."""
import sys, os, re, numpy as np
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union
from shapely import prepared
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', 'pedidos_2026-11-26', 't06b_chao_azul')))
import aplicar as t06b                       # ler / tris / regravar (só índice e descritores de submalha)
import subprocess, tempfile
REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))
def velho_arq(nome):                           # malha de antes do 7b, direto do git (c0d499665^)
    d = subprocess.run(['git', '-C', REPO, 'show', 'c0d499665^:PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_%s.asset' % nome],
                       capture_output=True, check=True).stdout
    f = os.path.join(tempfile.gettempdir(), 'item04_velho_%s.asset' % nome); open(f, 'wb').write(d); return f
def poligono_velho(nome):                      # área da faixa/anel ORIGINAIS (pré-7b), pelas faces horizontais da malha
    m = t06b.ler(velho_arq(nome)); P = m['pos']; ps = []
    for si in range(len(m['subs'])):
        for t in t06b.tris(m, si):
            a, b, c = P[t]; g = np.cross(b - a, c - a)
            if abs(g[1]) > 0.9 * np.linalg.norm(g) > 0: ps.append(Polygon(P[t][:, [0, 2]]).buffer(0))
    return prepared.prep(unary_union(ps).buffer(-0.02))
for fonte, velho, saida in (('Piso_quarteiroes', 'Piso_quarteiroes', 'Bairro_Parque_Calcada_beirarua'),
                            ('Calcada_interna', 'Calcada_interna', 'Bairro_Parque_Calcada_anel_rua')):
    m = t06b.ler('antes/Bairro_Parque_%s.asset' % fonte); P = m['pos']; zona = poligono_velho(velho)
    novos, cont = [], []
    for si in range(len(m['subs'])):
        T = t06b.tris(m, si); fica = np.array([not zona.contains(Point(*P[t][:, [0, 2]].mean(0))) for t in T], bool) if len(T) else np.zeros(0, bool)
        novos.append(T[fica]); cont.append((len(T), int(fica.sum())))
    txt = t06b.regravar(m, novos)
    txt = re.sub(r'^  m_Name: .*$', '  m_Name: ' + saida, txt, count=1, flags=re.M)
    open('novos/%s.asset' % saida, 'w', encoding='utf-8', newline='\n').write(txt)
    print('%s <- %s: triângulos por submalha (antes, ficam) %s; vértices %d (os mesmos, byte a byte)' % (saida, fonte, cont, m['nv']))
