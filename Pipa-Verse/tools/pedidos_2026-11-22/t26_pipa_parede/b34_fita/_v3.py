# -*- coding: utf-8 -*-
# T26 b34 — _v3.py: da 2ª para a 3ª versão do sim2.py (registro; já aplicado). Nos CASOS PLANOS o chão vale como plano sem fim
# (262 amostras no mesmo nível, nenhuma vazia): ao deitar, a corrente anda até ~0,5 m para fora da nuvem de amostras e a 2ª versão
# respondia "sem chão" ali, deixando a ponta como a física deixou.
import io
s = io.open("sim2.py", encoding="utf-8").read()
a = "        if len(self.p) == 0: return np.full(len(Q), np.nan)\n        k = min(16"
b = "        if len(self.p) == 0: return np.full(len(Q), np.nan)\n        if self.plano: return np.full(len(Q), float(np.median(self.p[:, 1])))\n        k = min(16"
assert s.count(a) == 1; s = s.replace(a, b)
io.open("sim2.py", "w", encoding="utf-8", newline="\n").write(s)
print("ok")
