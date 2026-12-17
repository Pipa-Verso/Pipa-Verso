# -*- coding: utf-8 -*-
# T26 b34 — _v4.py: da 3ª para a 4ª versão do sim2.py (registro; já aplicado). A RAIZ (c00_00, presa na pipa a ~147 mm do chão)
# tem um laço de 140 mm de raio: ao apontar para o 1º osso já pousado ele entrava 65–72 mm no chão nos casos planos. Agora a
# raiz também gira em volta do trecho (regra com giro) e a pele DELA entra na conta da altura do 1º osso (o 1º trecho sobe até
# o laço da raiz livrar o chão).
import io
s = io.open("sim2.py", encoding="utf-8").read()
def tr(a, b):
    global s
    assert s.count(a) == 1, (s.count(a), a[:70]); s = s.replace(a, b)
tr("        cad = self.cad; rolo = [0.0] * len(cad)\n        for j in range(1, len(cad)):\n            b = cad[j]; D = [self.malhas[m].d[ids, 0] * self.S[b] for m, ids in ((0, self.vLinha[b]), (1, self.vLaco[b])) if len(ids)]\n",
   "        cad = self.cad; rolo = [0.0] * len(cad)\n        for j in range(0, len(cad)):\n            b = cad[j]\n")
tr("                b = self.cad[j]; f = np.inf\n                for m, ids in ((0, self.vLinha[b]),) + (((1, self.vLaco[b]),) if quem == \"pele\" else ()):\n                    if len(ids) == 0: continue\n                    x = V[m][ids, 1] - G[m][ids]; x = x[np.isfinite(x)]\n                    if len(x): f = min(f, float(x.min()))\n",
   "                b = self.cad[j]; f = np.inf; r0 = self.cad[0]\n                grupos = ((0, self.vLinha[b]),) + (((1, self.vLaco[b]),) if quem == \"pele\" else ())\n                if j == 1: grupos += ((0, self.vLinha[r0]),) + (((1, self.vLaco[r0]),) if quem == \"pele\" else ())   # a pele da raiz decide com o 1º osso\n                for m, ids in grupos:\n                    if len(ids) == 0: continue\n                    x = V[m][ids, 1] - G[m][ids]; x = x[np.isfinite(x)]\n                    if len(x): f = min(f, float(x.min()))\n")
io.open("sim2.py", "w", encoding="utf-8", newline="\n").write(s)
print("ok")
