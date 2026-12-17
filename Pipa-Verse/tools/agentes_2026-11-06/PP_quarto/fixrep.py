import re
NOVO_J = '''def rep(s, a, b):
    CR, LF = chr(13), chr(10)
    for eol in (CR + LF, LF):
        aa, bb = a.replace(LF, eol), b.replace(LF, eol)
        if s.count(aa) == 1: return s.replace(aa, bb)
    raise SystemExit(f'trecho nao achado 1 vez: {a[:90]!r}')
'''
NOVO_T = '''def rep(a, b):
    global s
    CR, LF = chr(13), chr(10)
    for eol in (CR + LF, LF):
        aa, bb = a.replace(LF, eol), b.replace(LF, eol)
        if s.count(aa) == 1: s = s.replace(aa, bb); return
    raise SystemExit(f'trecho nao achado 1 vez: {a[:80]!r}')
'''
for f, novo, pat in [('patch_jogo.py', NOVO_J, r'def rep\(s, a, b\):.*?raise SystemExit\([^\n]*\n'), ('patch_tela_abertura.py', NOVO_T, r'def rep\(a, b\):.*?raise SystemExit\([^\n]*\n')]:
    t = open(f, encoding='utf-8', newline='').read()
    t2, n = re.subn(pat, lambda m: novo, t, count=1, flags=re.S)
    print(f, n)
    open(f, 'w', encoding='utf-8', newline='').write(t2)
