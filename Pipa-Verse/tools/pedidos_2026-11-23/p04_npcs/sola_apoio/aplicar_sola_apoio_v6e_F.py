# 26/11/2026 (P04): aplica/desfaz juntas a v6e (Avatar/PesNoChaoNpc.cs) e a parte [F] (Avatar/LimitePernasNpc.cs). Ou entram as duas, ou nenhuma.
import subprocess, sys, os
AQUI = os.path.dirname(os.path.abspath(__file__)); D = "--desfazer" in sys.argv
ordem = ["aplicar_limite_ombro.py", "aplicar_sola_apoio_v6e.py"] if D else ["aplicar_sola_apoio_v6e.py", "aplicar_limite_ombro.py"]
feitos = []
for a in ordem:
    r = subprocess.run([sys.executable, "-I", os.path.join(AQUI, a)] + (["--desfazer"] if D else []), capture_output=True, text=True, encoding="utf-8", errors="replace")
    print(r.stdout.strip()[:160])
    if r.returncode != 0:
        for f in reversed(feitos):
            subprocess.run([sys.executable, "-I", os.path.join(AQUI, f)] + ([] if D else ["--desfazer"]))
        sys.exit(1)
    feitos.append(a)
