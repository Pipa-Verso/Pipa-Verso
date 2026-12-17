"""Troca exata de trechos num .cs respeitando BOM e quebra de linha do arquivo.
Uso: python trocar.py arquivo.cs trocas.py  (trocas.py define TROCAS = [(antigo, novo, n_esperado), ...] com \n)
Grava num .novo ao lado e troca (os.replace), com novas tentativas se o arquivo estiver preso por outro processo."""
import sys, runpy, os, time
arq, tr = sys.argv[1], sys.argv[2]
raw = open(arq, 'rb').read(); bom = raw[:3] == b'\xef\xbb\xbf'
s = raw.decode('utf-8-sig'); crlf = s.count('\r\n') > s.count('\n') / 2
nl = '\r\n' if crlf else '\n'
s = s.replace('\r\n', '\n')
for item in runpy.run_path(tr)['TROCAS']:
    a, b = item[0], item[1]; n = item[2] if len(item) > 2 else 1
    c = s.count(a)
    if c != n: sys.exit(f"ERRO: esperado {n}, achado {c}: {a[:80]!r}")
    s = s.replace(a, b)
s = s.replace('\n', nl)
dados = (b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8')
for tent in range(10):
    try:
        with open(arq + '.novo', 'wb') as f: f.write(dados)
        os.replace(arq + '.novo', arq)
        break
    except OSError as e:
        print('tentando de novo:', e); time.sleep(1.5)
else:
    sys.exit('ERRO: não consegui gravar ' + arq)
print(f"ok {arq} ({'CRLF' if crlf else 'LF'})")
