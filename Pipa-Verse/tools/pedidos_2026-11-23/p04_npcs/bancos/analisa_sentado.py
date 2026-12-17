# -*- coding: utf-8 -*-
"""P04_V5 (25/11/2026) — reprodução FORA do Unity do "NPC sentado dentro do banco/cadeira", com a malha REAL do corpo assada no Play
(medidas/sentado_<nome>.json, gravado por tools/ue/rs/p04_dump_sentado.cs) e a malha real do assento no mundo.
  1) conta os vértices do corpo DENTRO do assento, por REGIÃO (mao, antebraco, braco, coxa, quadril, canela, pe, tronco, cabeca) e a profundidade;
     banco (malha fechada): paridade vertical; cadeira (malha aberta): face de trás (raio do vértice para cima acha a face pelo lado de trás < 6 cm);
  2) procura subida s (0…0,30 m) e frente f (−0,05…+0,30 m) do corpo inteiro com 0 vértices dentro e bumbum (quadril/coxa) ≤ 8 mm do topo;
  3) o mesmo SEM mãos/antebraços (se só assim zera, a causa é a pose das mãos apoiadas abaixo do topo → mãos sobem até o topo, não o corpo).
Uso: python -I analisa_sentado.py medidas/sentado_*.json     Saída: bancos/analisa_sentado.txt"""
import sys, os, json, glob
import numpy as np
try: sys.stdout.reconfigure(encoding='utf-8')
except Exception: pass
np.seterr(all='ignore')
AQUI = os.path.dirname(os.path.abspath(__file__))

def ler(arq):
    d = json.load(open(arq, encoding="utf-8"))
    P = np.array(d["P"], float).reshape(-1, 3); R = np.array(d["R"]); A = np.array(d["A"], float).reshape(-1, 3); AT = np.array(d["AT"], int).reshape(-1, 3)
    return d, P, R, A, AT

class Paridade:
    """Malha fechada: ponto dentro se o nº de faces acima dele (no mesmo x,z) é ímpar. Vetorizado: pontos × triângulos."""
    def __init__(self, A, AT):
        self.a, self.b, self.c = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]
    def acima(self, Q):
        a, b, c = self.a, self.b, self.c; x = Q[:, 0:1]; z = Q[:, 2:3]
        d = (b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2])
        with np.errstate(divide="ignore", invalid="ignore"):
            l1 = ((b[:, 2] - c[:, 2]) * (x - c[:, 0]) + (c[:, 0] - b[:, 0]) * (z - c[:, 2])) / d
            l2 = ((c[:, 2] - a[:, 2]) * (x - c[:, 0]) + (a[:, 0] - c[:, 0]) * (z - c[:, 2])) / d
        l3 = 1 - l1 - l2; m = (np.abs(d) > 1e-12) & (l1 >= 0) & (l2 >= 0) & (l3 >= 0)
        yc = l1 * a[:, 1] + l2 * b[:, 1] + l3 * c[:, 1]
        return m, yc
    def dentro(self, Q):
        m, yc = self.acima(Q); return (np.sum(m & (yc > Q[:, 1:2]), axis=1) % 2) == 1
    def topo_abaixo(self, Q):
        m, yc = self.acima(Q); yy = np.where(m & (yc <= Q[:, 1:2] + 1e-6), yc, -np.inf); return yy.max(axis=1)

class FaceDeTras:
    """Malha aberta: o vértice está atrás de uma face se o raio dele para CIMA acha a face com normal para cima a < 6 cm (ele está sob a casca)."""
    def __init__(self, A, AT):
        self.a, self.b, self.c = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]; self.n = np.cross(self.b - self.a, self.c - self.a)
        self.par = Paridade(A, AT)
    def dentro(self, Q, dist=0.06):
        m, yc = self.par.acima(Q); up = self.n[:, 1] > 0
        dy = yc - Q[:, 1:2]; return np.any(m & up & (dy > 1e-5) & (dy < dist), axis=1)
    def topo_abaixo(self, Q): return self.par.topo_abaixo(Q)

def analisar(arq, sb):
    d, P, R, A, AT = ler(arq)
    if len(A) == 0: sb.append(f"{d['nome']}: SEM malha do assento"); return
    g = FaceDeTras(A, AT) if d["tipo"] == "cadeira" else Paridade(A, AT)
    lo, hi = A.min(0) - 0.05, A.max(0) + 0.05
    perto = np.all((P >= lo - np.array([0.05, 0.05, 0.05])) & (P <= hi + np.array([0.05, 0.10, 0.05])), axis=1)   # só o que pode tocar o assento
    Q, RQ = P[perto], R[perto]
    fw = np.array(d["frente"], float); fw[1] = 0; fw /= max(1e-6, np.linalg.norm(fw))
    den = g.dentro(Q); regs = {r: int(np.sum(den & (RQ == r))) for r in np.unique(RQ)}
    par = g.par if hasattr(g, 'par') else g
    if den.any():
        m, yc = par.acima(Q[den]); cima = np.where(m & (yc > Q[den][:, 1:2]), yc, np.inf).min(axis=1)   # face de cima mais próxima
        fundo = float(np.max(np.where(np.isfinite(cima), cima - Q[den][:, 1], 0)))
    else: fundo = 0.0
    sb.append(f"{d['nome']} ({d['tipo']}: {d['assento']}) clipe {d['clipe']} | AssentoNpc: {d['assentoNpc']}")
    sb.append(f"  AGORA: {int(den.sum())} vértices do corpo dentro do assento (fundo {fundo*1000:.0f} mm) por região: " + ", ".join(f"{k} {v}" for k, v in sorted(regs.items(), key=lambda x: -x[1]) if v))
    bum = np.isin(RQ, ["quadril", "coxa"])
    for rot, usar in (("corpo inteiro", np.ones(len(Q), bool)), ("sem mãos/antebraços", ~np.isin(RQ, ["mao", "antebraco"]))):
        melhor = None
        for f in np.arange(-0.05, 0.301, 0.03):
            for s in np.arange(0.0, 0.301, 0.005):
                QQ = Q[usar] + fw * f + np.array([0, s, 0]); n = int(g.dentro(QQ).sum())
                if n: continue
                QB = Q[bum & usar] + fw * f + np.array([0, s, 0]); tb = g.topo_abaixo(QB); ok = np.isfinite(tb)
                if ok.sum() < 8: continue
                gap = float(np.min(QB[ok][:, 1] - tb[ok]))
                if 0 <= gap <= 0.008 and (melhor is None or abs(f) + s < abs(melhor[0]) + melhor[1]): melhor = (f, s, gap)
                break
        sb.append(f"  {rot}: " + (f"0 dentro com subida {melhor[1]*100:.1f} cm, frente {melhor[0]*100:.0f} cm, bumbum {melhor[2]*1000:.1f} mm" if melhor else "SEM solução com 0 dentro e bumbum ≤ 8 mm (subida 0–30 cm, frente −5…+30 cm)"))

def main():
    arqs = sys.argv[1:] or glob.glob(os.path.join(AQUI, "..", "medidas", "sentado_*.json"))
    sb = []
    for a in arqs: analisar(a, sb)
    t = "\n".join(sb) if sb else "nenhum sentado_*.json (gravar no Play com p04_dump_sentado.cs)"
    open(os.path.join(AQUI, "analisa_sentado.txt"), "w", encoding="utf-8").write(t + "\n"); print(t)
if __name__ == "__main__": main()
