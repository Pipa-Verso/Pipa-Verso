# -*- coding: utf-8 -*-
"""P04 V5f: monta numa cópia (ens_v5f_<hora>/Scripts) os três patches JUNTOS contra o disco de agora — 12 v2, 13b (sobre o PesNoChaoNpc do 12)
e 15 (Personagem) — para a compilação a seco antes de aplicar. Não toca em Assets."""
import os, sys, shutil, time, subprocess, importlib.util
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
dst = os.path.join(AQUI, "ens_v5f_" + time.strftime("%H%M%S"), "Scripts"); os.makedirs(dst)
r = subprocess.run([sys.executable, "-I", os.path.join(AQUI, "patch12", "aplicar12.py"), "--copia", dst], capture_output=True, text=True, encoding="utf-8"); print(r.stdout.strip().splitlines()[-1])
spec = importlib.util.spec_from_file_location("a13", os.path.join(AQUI, "patch13b", "aplicar13b.py")); a = importlib.util.module_from_spec(spec); spec.loader.exec_module(a)
for rel, trocas in a.P.items():
    src = os.path.join(dst, rel) if os.path.exists(os.path.join(dst, rel)) else os.path.join(a.RAIZ, rel)
    t = open(src, encoding="utf-8-sig").read().replace("\r\n", NL)
    for x, y in trocas:
        assert t.count(x) == 1, (rel, x[:60]); t = t.replace(x, y)
    os.makedirs(os.path.dirname(os.path.join(dst, rel)), exist_ok=True); open(os.path.join(dst, rel), "w", encoding="utf-8").write(t); print("13b em", rel)
os.makedirs(os.path.join(dst, "Mundo"), exist_ok=True); shutil.copy(os.path.join(AQUI, "patch13b", "Scripts", "Mundo", "CadeiraConferida.cs"), os.path.join(dst, "Mundo"))
os.environ["P04_ALVO"] = os.path.join(dst, "Personagem.cs"); shutil.copy(os.path.join(a.RAIZ, "Personagem.cs"), os.environ["P04_ALVO"])
r = subprocess.run([sys.executable, "-I", os.path.join(AQUI, "patch15", "aplicar15.py"), "0.8052"], capture_output=True, text=True, encoding="utf-8", env=os.environ); print(r.stdout.strip())
print(dst)
