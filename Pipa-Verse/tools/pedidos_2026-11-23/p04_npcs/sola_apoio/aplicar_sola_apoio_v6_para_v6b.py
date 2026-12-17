# 26/11/2026 (P04 SOLA DO APOIO): troca a v6 (hoje aplicada em Assets, sem commit) pela v6b. Uso: python -I aplicar_sola_apoio_v6_para_v6b.py [--desfazer]
# Aplicar: se a v6 estiver no arquivo, desfaz a v6 e aplica a v6b; se o arquivo ja estiver no HEAD (v5), so aplica a v6b.
# --desfazer: tira a v6b e deixa o arquivo como no commit 2ceeafd46 (v5) - NAO volta para a v6.
# Se a v6b nao encaixar depois de tirar a v6, a v6 e reaplicada: o arquivo nunca fica num estado que nao foi medido ou commitado.
import subprocess, sys, os
AQUI = os.path.dirname(os.path.abspath(__file__))


def roda(nome, *args):
    r = subprocess.run([sys.executable, "-I", os.path.join(AQUI, nome), *args], capture_output=True, text=True, encoding="utf-8", errors="replace")
    print(r.stdout.strip()[:200])
    return r.returncode


if "--desfazer" in sys.argv:
    sys.exit(roda("aplicar_sola_apoio_v6b.py", "--desfazer"))
tinha_v6 = roda("aplicar_sola_apoio_v6.py", "--desfazer") == 0   # falha (sem gravar) se a v6 nao estiver aplicada
if roda("aplicar_sola_apoio_v6b.py") != 0:
    if tinha_v6:
        roda("aplicar_sola_apoio_v6.py")
    sys.exit(1)
sys.exit(0)
