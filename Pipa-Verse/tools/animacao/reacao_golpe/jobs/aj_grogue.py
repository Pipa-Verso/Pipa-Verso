p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
i = s.index('elif REACAO == "grogue":'); j = s.index('elif REACAO == "empurrao_r":'); b = s[i:j]
rep = [("hz=_k(lambda t: -0.03 - 0.006 * (1 - math.cos(2 * _T * t))),", "hz=_k(lambda t: -0.018 - 0.005 * (1 - math.cos(2 * _T * t))),   # v2: pé de trás entrava no chão com -3 cm"),
       ("inc=_k(lambda t: 6.0 + 4.0 * math.sin(2 * _T * t + 0.3)),", "inc=_k(lambda t: 3.0 + 3.5 * math.sin(2 * _T * t + 0.3)),"),
       ("    W_B = [(0, 1.0), (59, 1.0)]", "    DEDO = [(0, 40.0), (60, 40.0)]   # dedos até 40° (lei) com o calcanhar de trás alto\n    W_B = [(0, 1.0), (59, 1.0)]")]
for a, c in rep:
    assert b.count(a) == 1, a[:40]; b = b.replace(a, c)
open(p, "w", encoding="utf-8").write(s[:i] + b + s[j:]); print("ok")
