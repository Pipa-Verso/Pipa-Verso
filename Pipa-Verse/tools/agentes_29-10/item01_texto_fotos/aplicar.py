import sys
p = sys.argv[1]
b = open(p, 'rb').read()
crlf = b'\r\n' in b
nl = b'\r\n' if crlf else b'\n'
old = 'N("Fotografias de crianças numa laje. Pedaços de papel colorido. Uma pipinha dourada."),'.encode('utf-8')
ind = b' ' * 16
new = ('N("Lembra na outra temporada de pipas, foi dahora."),   // 29/10/2026 (Eduardo, item 1): troca do texto das fotografias').encode('utf-8') + nl + ind + 'N("Veja essa foto que tiramos, lembra mano?"),'.encode('utf-8')
n = b.count(old)
if n != 1:
    print("ACHADOS=%d (esperado 1) - nada feito" % n); sys.exit(1)
open(p, 'wb').write(b.replace(old, new))
print("OK trocado")
