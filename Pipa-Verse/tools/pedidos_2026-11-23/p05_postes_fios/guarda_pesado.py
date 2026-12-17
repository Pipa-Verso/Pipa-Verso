# P05 (26/11, regra do coordenador): processo pesado (> 500 MB: censo, ensaio, obstáculos) NÃO roda com trava do Unity de OUTRO nem com Unity
# aberto que não seja do P05 — derrubou o Play do andar às 01:39. Importar no começo do script: `import guarda_pesado`.
import os, subprocess, sys
T = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"
dono = open(T + "/dono.txt", encoding="utf-8").read().strip() if os.path.exists(T + "/dono.txt") else ""
if os.path.isdir(T) and not dono.startswith("P05"):
    sys.exit(f"guarda: trava do Unity de outro ({dono or 'sem dono'}) — não rodo processo pesado agora")
if not dono.startswith("P05"):
    n = subprocess.run(["powershell", "-NoProfile", "-c", "(Get-Process Unity -EA SilentlyContinue | Measure-Object).Count"], capture_output=True, text=True).stdout.strip()
    if n not in ("", "0"): sys.exit("guarda: há Unity aberto e a trava não é do P05 — não rodo processo pesado agora")
