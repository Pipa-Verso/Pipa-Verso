# -*- coding: utf-8 -*-
# T26 b33 — sim33.py: o simulador do b32 (b32_fita/sim.py, NÃO editado: é importado) com duas mudanças para caber na etapa S da
# rodada_b33.sh (teto 60 s) e ficar mais perto do que o aplicar.py do b33 faz:
#   1. a REGRA usa, por trecho, no máximo 24 vértices (os 12 mais longe do osso + 12 espalhados pelo resto) — o jogo usa 96 para
#      pousar e 24 para conferir; a MEDIDA de antes e de depois continua com TODOS os vértices (o que a regra não viu aparece nela);
#   2. só a 1ª malha de cada caso (LOD0): os LODs repetem os mesmos ossos.
# O que continua DIFERENTE do jogo (o simulador não tem como fazer): a conferência "nunca dentro" do jogo é um raio do osso até o
# vértice contra o COLISOR; aqui são só os planos gravados. A volta ao que o resolvedor deixou (trecho sem lugar) não é simulada.
#   python sim33.py --coleta ARQ | --auto | (sem argumento: modo log do b32)
import os, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "b32_fita"))
import sim

REGRA = 24
Base = sim.Cauda


class Rapida(Base):
    def __init__(self, pele, caso):
        Base.__init__(self, pele, caso)
        self.cheio = self.dono; self.red = {}
        for b, l in self.dono.items():
            if len(l) <= REGRA: self.red[b] = l; continue
            def longe(i):
                d = max(self.inf[i], key=lambda x: x[1])[2]; return -(d[0] * d[0] + d[1] * d[1] + d[2] * d[2])
            o = sorted(l, key=longe); m = REGRA // 2; resto = o[m:]
            self.red[b] = o[:m] + [resto[(i * len(resto)) // (REGRA - m)] for i in range(REGRA - m)]

    def pousar(self):
        self.dono = self.red
        try: return Base.pousar(self)
        finally: self.dono = self.cheio


_ler = sim.ler_coleta


def ler_lod0(arq):
    pele, casos = _ler(arq)
    return pele, {k: v for k, v in casos.items() if k[1] == "0"}


sim.Cauda = Rapida; sim.ler_coleta = ler_lod0
if __name__ == "__main__":
    sys.exit(sim.main())
