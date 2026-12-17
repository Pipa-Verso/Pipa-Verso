# -*- coding: utf-8 -*-
"""P04 (25/11): reescreve o bloco --desfazer dos patches SOLA, TORNOZELO e DIGO para reverter SÓ os trechos de cada um (o outro patch no
mesmo arquivo fica). Escrito em arquivo porque o heredoc do terminal engole as barras invertidas."""
import os
AQUI = os.path.dirname(os.path.abspath(__file__))
BLOCO = (
    '    if "--desfazer" in sys.argv:   # reverte SÓ os trechos deste patch (o outro patch no mesmo arquivo fica)\n'
    '        if not copia and not travas: print("FALHA: exige as travas"); return 1\n'
    '        alvo = os.path.join(copia or RAIZ, REL); raw = open(alvo, "rb").read(); bom = raw[:3] == b"\\xef\\xbb\\xbf"; t = raw.decode("utf-8-sig"); crlf = "\\r\\n" in t; t = t.replace("\\r\\n", NL)\n'
    '        for a, b in reversed(TROCAS):\n'
    '            if t.count(b) != 1: print(f"FALHA ao desfazer: trecho {t.count(b)}x: {b[:60]!r}"); return 1\n'
    '            t = t.replace(b, a)\n'
    '        open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\\r\\n") if crlf else t); print("desfeito (só este patch):", REL); return 0\n'
)
FIM = 'print("desfeito (só este patch):", REL); return 0\n'
for rel in ("patchsola/aplicarSola.py", "patchtz/aplicarTz.py", "patchdigo/aplicarDigo.py"):
    p = os.path.join(AQUI, rel); s = open(p, encoding="utf-8").read()
    i = s.index('    if "--desfazer" in sys.argv:'); j = s.index(FIM, i) + len(FIM)
    s = s[:i] + BLOCO + s[j:]; open(p, "w", encoding="utf-8").write(s)
    compile(s, p, "exec"); print(rel, "compila")
