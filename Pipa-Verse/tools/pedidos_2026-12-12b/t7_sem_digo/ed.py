# edição exata (texto antigo tem de existir 1 vez), preservando BOM e fim de linha do arquivo
import sys
def rep(p, old, new, n=1):
    raw = open(p, 'rb').read(); bom = raw.startswith(b'\xef\xbb\xbf'); t = raw.decode('utf-8-sig')
    crlf = '\r\n' in t
    if crlf: t = t.replace('\r\n', '\n')
    c = t.count(old)
    if c != n: raise SystemExit(f'{p}: esperado {n}, achado {c}: {old[:90]!r}')
    t = t.replace(old, new)
    if crlf: t = t.replace('\n', '\r\n')
    open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + t.encode('utf-8'))
