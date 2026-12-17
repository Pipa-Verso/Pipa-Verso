import sys
def edit(path, pares):
    raw=open(path,'rb').read(); bom=raw.startswith(b'\xef\xbb\xbf'); s=raw.decode('utf-8-sig'); crlf='\r\n' in s
    s=s.replace('\r\n','\n')
    for a,b in pares:
        n=s.count(a)
        if n!=1: sys.exit(f'{path}: {n}x: {a[:70]!r}')
        s=s.replace(a,b)
    if crlf: s=s.replace('\n','\r\n')
    open(path,'wb').write((b'\xef\xbb\xbf' if bom else b'')+s.encode('utf-8'))
