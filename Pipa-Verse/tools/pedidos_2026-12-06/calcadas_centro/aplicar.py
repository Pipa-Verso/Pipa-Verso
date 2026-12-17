"""06/12/2026 — calçadas do Centro: aplica em Assets as malhas geradas em novos/ (restaurar.py + preencher_valas.py).
--conferir : grava manifesto.json com o md5 de HOJE de cada destino (partida) e mostra a lista.
--aplicar  : exige trava tools/.trava_unity com "calcadas centro", Unity FECHADO e md5 de hoje = manifesto; copia o original
             para antes/ (cópia datada) e grava o novo. Registro em antes/md5_aplicar.json.
--desfazer : volta as cópias de antes/ onde o md5 ainda for o gravado."""
import sys, os, json, glob, shutil, hashlib, subprocess
sys.stdout.reconfigure(encoding="utf-8")
AQUI = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
U = os.path.join(REPO, "PipaVerse-Unity63"); NOVOS = os.path.join(AQUI, "novos"); ANTES = os.path.join(AQUI, "antes")
MAN = os.path.join(AQUI, "manifesto.json"); REG = os.path.join(ANTES, "md5_aplicar.json")
PASTAS = [r"Assets\PipaVerse\Cenario\ReeloCity\Recortes", r"Assets\PipaVerse\Environment\Shops\Shared\MalhasCortadas"]
md5 = lambda c: hashlib.md5(open(c, "rb").read()).hexdigest()
def destino(nome):
    for p in PASTAS:
        c = os.path.join(U, p, nome)
        if os.path.exists(c): return c
    raise SystemExit("destino não achado: " + nome)
modo = sys.argv[1] if len(sys.argv) > 1 else "--conferir"
if modo == "--desfazer":
    for c, e in json.load(open(REG, encoding="utf-8")).items():
        if md5(c) == e["depois"]: shutil.copyfile(os.path.join(ANTES, os.path.basename(c)), c); print("desfeito:", c)
        else: print("NÃO desfeito (mudou depois):", c)
    sys.exit(0)
novos = sorted(glob.glob(os.path.join(NOVOS, "*.asset")))
if modo == "--conferir":
    man = {os.path.basename(n): {"destino": destino(os.path.basename(n)), "md5_partida": md5(destino(os.path.basename(n))), "md5_novo": md5(n)} for n in novos}
    json.dump(man, open(MAN, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for k, v in man.items(): print("%-46s %s -> %s  %s" % (k, v["md5_partida"][:8], v["md5_novo"][:8], os.path.relpath(v["destino"], U)))
    print(len(man), "malhas; manifesto.json gravado (nada em Assets)"); sys.exit(0)
if modo != "--aplicar": print(__doc__); sys.exit(0)
dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
if not os.path.exists(dono) or "calcadas centro" not in open(dono, encoding="utf-8", errors="ignore").read(): sys.exit("RECUSADO: trava do Unity")
if "Unity.exe" in subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True).stdout: sys.exit("RECUSADO: Unity aberto")
man = json.load(open(MAN, encoding="utf-8")); dif = [k for k, v in man.items() if md5(v["destino"]) != v["md5_partida"] or md5(os.path.join(NOVOS, k)) != v["md5_novo"]]
if dif: sys.exit("RECUSADO: mudou depois do manifesto: %s" % dif)
os.makedirs(ANTES, exist_ok=True); reg = {}
for k, v in man.items():
    c = v["destino"]; shutil.copyfile(c, os.path.join(ANTES, k)); shutil.copyfile(os.path.join(NOVOS, k), c)
    reg[c] = {"antes": v["md5_partida"], "depois": md5(c)}
json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False); print("APLICADO: %d malhas (cópias em antes/). Desfazer: python aplicar.py --desfazer" % len(reg))
