# -*- coding: utf-8 -*-
# i04 — compila a seco (csc do editor 6000.3.25f1, fora do Unity) o i04_aplicar.cs e o i04_desfazer.cs, cada um sozinho, com as
# referências do Assembly-CSharp-Editor (lista do Unity em Library/Bee). Não grava nada no projeto (saída numa pasta temporária).
# Rodar com a trava de compilação:  [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, io, sys, subprocess, tempfile, datetime
AQUI = os.path.dirname(os.path.abspath(__file__))
P = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag\Assembly-CSharp-Editor.rsp")
SAI = []
def L(s): SAI.append(s); print(s)

refs = []
for l in io.open(BEE, encoding="utf-8-sig").read().splitlines():
    if l.startswith(("-analyzer:", "/additionalfile:", "-refout:", "-out:")) or (l.startswith('"') and l.endswith('.cs"')): continue
    refs.append(l)
tmp = tempfile.mkdtemp(prefix="i04c_"); ruim = 0
L("i04 — compilação a seco em %s (csc do editor 6000.3.25f1, referências de %s)" % (datetime.datetime.now().strftime("%d/%m/%Y %H:%M"), BEE))
for f in ("i04_aplicar.cs", "i04_desfazer.cs"):
    rsp = os.path.join(tmp, f + ".rsp")
    io.open(rsp, "w", encoding="utf-8").write("\n".join(refs + ['-out:"%s"' % os.path.join(tmp, f + ".dll"), '"%s"' % os.path.join(AQUI, f)]) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
    L("  %s %s: %d erros (código de saída %d)" % ("OK   " if not erros and r.returncode == 0 else "FALHA", f, len(erros), r.returncode))
    for l in erros[:10]: L("       " + l[:300])
    ruim += 1 if erros or r.returncode else 0
L("RESULTADO: %s" % ("0 erros" if not ruim else "%d arquivo(s) com erro" % ruim))
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
sys.exit(1 if ruim else 0)
