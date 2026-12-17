p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
i = s.index('elif REACAO == "empurrao_b":'); j = s.index('elif REACAO == "empurrao_f":'); b = s[i:j]
rep = [("hf=[(0, 0.0), (3, 0.10), (6, 0.19),", "hf=[(0, 0.0), (3, 0.085), (6, 0.18),"),
       ('PES = {"Left": dict(f=[(0, 0.0), (1, 0.0), (6, 0.36), (14, 0.36)', 'PES = {"Left": dict(f=[(0, 0.0), (1, 0.0), (6, 0.28), (14, 0.28)'),
       ("l=[(0, 0.0), (1, 0.0), (6, 0.05), (14, 0.05)", "l=[(0, 0.0), (1, 0.0), (6, 0.04), (14, 0.04)")]
for a, c in rep:
    assert b.count(a) == 1, a[:40]; b = b.replace(a, c)
open(p, "w", encoding="utf-8").write(s[:i] + b + s[j:]); print("ok")
