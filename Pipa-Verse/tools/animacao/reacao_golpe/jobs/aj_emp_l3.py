p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
i = s.index('elif REACAO == "empurrao_l":'); j = s.index('elif REACAO == "empurrao_b":'); b = s[i:j]
rep = [('"Right": dict(f=[(0, 0.0), (4, 0.10), (16, 0.10), (22, 0.24), (24, 0.24)],\n                         l=[(0, 0.0), (4, -0.31), (16, -0.31), (22, -0.44), (24, -0.44)],',
        '"Right": dict(f=[(0, 0.0), (4, 0.16), (16, 0.16), (22, 0.24), (24, 0.24)],\n                         l=[(0, 0.0), (4, -0.34), (16, -0.34), (22, -0.44), (24, -0.44)],')]
for a, c in rep:
    assert b.count(a) == 1, a[:40]; b = b.replace(a, c)
open(p, "w", encoding="utf-8").write(s[:i] + b + s[j:]); print("ok")
