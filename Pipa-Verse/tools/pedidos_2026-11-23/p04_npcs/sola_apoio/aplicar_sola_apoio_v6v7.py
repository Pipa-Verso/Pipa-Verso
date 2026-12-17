# 26/11/2026 (P04 SOLA DO APOIO): aplica/desfaz a v6 (PesNoChaoNpc.cs) e a v7 (Demo/Missao.cs) juntas. Uso: python -I aplicar_sola_apoio_v6v7.py [--desfazer]
# Se a segunda nao encaixar, a primeira e desfeita: ou entram as duas, ou nenhuma.
import subprocess, sys, os
AQUI = os.path.dirname(os.path.abspath(__file__)); D = "--desfazer" in sys.argv
ordem = ["aplicar_sola_apoio_v7.py", "aplicar_sola_apoio_v6.py"] if D else ["aplicar_sola_apoio_v6.py", "aplicar_sola_apoio_v7.py"]
feitos = []
for a in ordem:
    r = subprocess.run([sys.executable, "-I", os.path.join(AQUI, a)] + (["--desfazer"] if D else []), capture_output=True, text=True, encoding="utf-8", errors="replace")
    print(r.stdout.strip()[:160])
    if r.returncode != 0:
        for f in reversed(feitos):
            subprocess.run([sys.executable, "-I", os.path.join(AQUI, f)] + ([] if D else ["--desfazer"]))
        sys.exit(1)
    feitos.append(a)
