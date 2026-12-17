"""Edição pontual (T28): python troca.py arquivo.json  — json = [[arquivo, [[antes, depois], ...]], ...].
Cada 'antes' tem de aparecer 1 vez. Mantém BOM e o fim de linha do arquivo (CRLF ou LF)."""
import io, json, sys

CR, LF = '\r\n', '\n'

def fim(t, crlf):
    t = t.replace(CR, LF)
    return t.replace(LF, CR) if crlf else t

for p, reps in json.load(io.open(sys.argv[1], encoding='utf-8')):
    raw = io.open(p, 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf')
    s = raw.decode('utf-8-sig')
    crlf = CR in s
    for a, b in reps:
        a, b = fim(a, crlf), fim(b, crlf)
        n = s.count(a)
        if n != 1:
            sys.exit(f'ERRO {p}: {n}x  {a[:80]!r}')
        s = s.replace(a, b)
    io.open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))
    print('ok', p, len(reps))
