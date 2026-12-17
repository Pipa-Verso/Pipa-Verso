# Troca, no roteiro da vaga, um "tr -d '<quebra de linha de verdade>'" pelo texto tr -d '\r\n' (o Python que editou o .sh escreveu o
# caractere em vez da sequência \r). Uso: python conserta_tr.py <arquivo.sh>
import sys
f = sys.argv[1]; b = open(f, "rb").read(); n = 0
for ruim in (b"tr -d '\n'", b"tr -d '\r'", b"tr -d '\r\n'"):
    n += b.count(ruim); b = b.replace(ruim, b"tr -d '\\r\\n'")
open(f, "wb").write(b); print("trocados", n)
