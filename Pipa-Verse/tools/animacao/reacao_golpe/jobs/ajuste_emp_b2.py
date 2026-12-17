p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
i = s.index('elif REACAO == "empurrao_b":'); j = s.index('elif REACAO == "empurrao_f":'); b = s[i:j]
a = "zb=[(6, 13, 0.06)], pb=[(6, 13, 16.0)])}"
assert b.count(a) == 1
b = b.replace(a, "zb=[(3, 7, 0.006), (6, 13, 0.06)], pb=[(6, 13, 16.0)])}   # (3,7): rola o pé na saída (dedo D -1,7 mm sem isso)")
open(p, "w", encoding="utf-8").write(s[:i] + b + s[j:]); print("ok")
