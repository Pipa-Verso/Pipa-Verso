p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
i = s.index('elif REACAO == "empurrao_l":'); j = s.index('elif REACAO == "empurrao_b":'); b = s[i:j]
rep = [("CAB = dict(e=[(0, 0.0), (3, 5.0), (9, 12.0), (12, 13.0), (15, 9.0), (20, 4.0), (24, 0.0)],\n               la=[(0, 0.0), (3, 8.0), (9, -8.0), (13, -6.0), (19, -3.0), (24, 0.0)],",
        "CAB = dict(e=[(0, 0.0), (3, 3.0), (9, 8.0), (12, 9.0), (15, 6.0), (20, 3.0), (24, 0.0)],\n               la=[(0, 0.0), (3, 6.0), (9, -5.0), (13, -4.0), (19, -2.0), (24, 0.0)],"),
       ('"Right": dict(f=[(0, 0.0), (4, -0.10), (16, -0.10), (22, 0.24), (24, 0.24)],', '"Right": dict(f=[(0, 0.0), (4, 0.03), (16, 0.03), (22, 0.24), (24, 0.24)],'),
       ("zb=[(0, 4, 0.05), (16, 22, 0.04)])}", "zb=[(0, 4, 0.05), (16, 22, 0.04)], pb=[(16, 22, 12.0)])}   # ponta desce no balanço (tornozelo D -20,8° sem isso)"),
       ("W_B = [(0, 0.0), (2, 1.0), (19, 1.0), (23, 0.0), (24, 0.0)]", "W_B = [(0, 0.0), (1, 1.0), (19, 1.0), (23, 0.0), (24, 0.0)]")]
for a, c in rep:
    assert b.count(a) == 1, a[:40]; b = b.replace(a, c)
open(p, "w", encoding="utf-8").write(s[:i] + b + s[j:]); print("ok")
