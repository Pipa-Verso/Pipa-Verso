# Passo 1: monta a BASE = projeto depois do aplicador do T03 anterior, numa copia (base/Assets/...).
# Copia os 19 .asset que o anterior muda e roda  t03_faces_predios/aplicar.py --copia base
import os, sys, shutil, subprocess, json, hashlib
AQUI = os.path.dirname(os.path.abspath(__file__))
T03 = os.path.join(AQUI, "..", "t03_faces_predios")
sys.path.insert(0, T03)
import aplicar as ant
BASE = os.path.join(AQUI, "base")
por, _, _ = ant.plano()
for a in por:
    os.makedirs(os.path.join(BASE, "Assets", os.path.dirname(a)), exist_ok=True)
    shutil.copy2(os.path.join(ant.PROJ, "Assets", a), os.path.join(BASE, "Assets", a))
r = subprocess.run([sys.executable, os.path.join(T03, "aplicar.py"), "--copia", BASE], capture_output=True, text=True, cwd=T03)
print("\n".join(r.stdout.splitlines()[-3:])); print(r.stderr[-2000:])
md = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
man = {a: dict(original=md(os.path.join(ant.PROJ, "Assets", a)), depois_t03=md(os.path.join(BASE, "Assets", a))) for a in por}
json.dump(man, open(os.path.join(AQUI, "base_md5.json"), "w"), indent=1)
print(len(man), "arquivos na base")
