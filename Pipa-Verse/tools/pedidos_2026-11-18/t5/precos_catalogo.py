# T5: preço de loja das pipas-modelo = 25% (arredondado a 10), sem mexer no resto do catalogo.json
import re, sys
p = sys.argv[1]; raw = open(p, "rb").read().decode("utf-8")
n = [0]
def f(m):
    n[0] += 1; v = int(m.group(2)); return m.group(1) + str(int(round(v * 0.25 / 10) * 10))
novo = re.sub(r'("preco":\s*)(\d+)', f, raw)
open(p, "wb").write(novo.encode("utf-8")); print(n[0], "preços")
