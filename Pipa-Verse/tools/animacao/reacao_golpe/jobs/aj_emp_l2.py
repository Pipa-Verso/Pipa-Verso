p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
i = s.index('elif REACAO == "empurrao_l":'); j = s.index('elif REACAO == "empurrao_b":'); b = s[i:j]
rep = [('"Right": dict(f=[(0, 0.0), (4, 0.03), (16, 0.03), (22, 0.24), (24, 0.24)],', '"Right": dict(f=[(0, 0.0), (4, 0.10), (16, 0.10), (22, 0.24), (24, 0.24)],'),
       ("hz=[(0, 0.0), (3, -0.01), (6, -0.02), (12, -0.03), (15, -0.032), (19, -0.02), (24, 0.0)],", "hz=[(0, 0.0), (3, -0.008), (6, -0.015), (12, -0.022), (15, -0.024), (19, -0.015), (24, 0.0)],"),
       ("gs=[(0, 0.0), (3, -25.0), (6, -18.0), (9, -8.0), (13, 0.0), (24, 0.0)],", "gs=[(0, 0.0), (2, -16.0), (4, -24.0), (7, -16.0), (10, -7.0), (13, 0.0), (24, 0.0)],")]
for a, c in rep:
    assert b.count(a) == 1, a[:40]; b = b.replace(a, c)
open(p, "w", encoding="utf-8").write(s[:i] + b + s[j:]); print("ok")
