# -*- coding: utf-8 -*-
# T02 (26/11/2026): prova do aplicador em cópia + compilação a seco do Assembly-CSharp com o FiosLod.cs corrigido (csc do editor
# 6000.3.25f1; lista de arquivos = a do seco do P05 de hoje, com os arquivos ATUAIS do projeto e o FiosLod trocado pela cópia aplicada).
# Rodar com a trava de compilação:  [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, io, subprocess, tempfile, shutil, hashlib, datetime, glob
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BASE_RSP = os.path.join(RAIZ, r"tools\pedidos_2026-11-23\p05_postes_fios\fios_lod_26-11\seco\seco.rsp")
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
SAI = []
def L(s): print(s); SAI.append(s)
def py(*a): r = subprocess.run([sys.executable, os.path.join(AQUI, "aplicar.py"), *a], capture_output=True, text=True, encoding="utf-8", errors="replace"); return r.returncode, r.stdout
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
L("T02 compilar.py " + datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
c = tempfile.mkdtemp(prefix="t02_"); shutil.copy2(os.path.join(SCR, "FiosLod.cs"), os.path.join(c, "FiosLod.cs")); m0 = md5(os.path.join(c, "FiosLod.cs"))
r, o = py(); L(f"sem modo -> {r} (esperado 2)")
r, o = py("--conferir", "--copia", c); L(f"--conferir cópia -> {r}: {o.strip().splitlines()[-1]}")
r, o = py("--aplicar", "--copia", c); L(f"--aplicar sem dono.txt -> {r} (esperado 3)")
io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("T05 outra\n"); r, o = py("--aplicar", "--copia", c); L(f"--aplicar dono de outro -> {r} (esperado 3)")
io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("T02\n"); r, o = py("--aplicar", "--copia", c); L(f"--aplicar dono T02 -> {r}: {o.strip().splitlines()[-1]}")
r2, _ = py("--aplicar", "--copia", c); L(f"2º --aplicar -> {r2} (esperado 3)")
m1 = md5(os.path.join(c, "FiosLod.cs")); ok_ap = r == 0 and m1 == md5(os.path.join(AQUI, "novo", "FiosLod.cs"))
# compilação: lista do seco do P05 (533 arquivos), trocando as 2 cópias dele pelos arquivos de hoje e o FiosLod pela cópia aplicada
linhas = [l.rstrip("\n") for l in io.open(BASE_RSP, encoding="utf-8")]
out = []
for l in linhas:
    if l.startswith("-out:"): l = '-out:"%s"' % os.path.join(c, "seco.dll")
    elif l.endswith('FiosLod.cs"'): l = '"%s"' % os.path.join(c, "FiosLod.cs")
    elif l.endswith('seco\\CenasSetores.cs"'): l = '"%s"' % os.path.join(SCR, "Mundo", "CenasSetores.cs")
    out.append(l)
tem = {l.strip('"').lower().replace("/", "\\") for l in out if l.endswith('.cs"')}
novos = []
for f in glob.glob(os.path.join(SCR, "**", "*.cs"), recursive=True):     # .cs de hoje que a lista de ontem não tem
    if "\\editor\\" in f.lower() or f.lower().endswith("\\fioslod.cs"): continue
    if f.lower() not in tem: novos.append('"%s"' % f)
out += novos; rsp = os.path.join(c, "seco.rsp"); io.open(rsp, "w", encoding="utf-8").write("\n".join(out) + "\n")
n = sum(1 for l in out if l.endswith('.cs"')); L(f"compilando Assembly-CSharp: {n} arquivos .cs ({len(novos)} novos desde a lista do P05)")
r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
erros = [l for l in (r.stdout + r.stderr).splitlines() if "error CS" in l]
L(f"csc código {r.returncode}; {len(erros)} error CS"); [L("  " + e) for e in erros[:30]]
os.remove(os.path.join(c, "dono.txt")); io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("T02\n")
d, o = py("--desfazer", "--copia", c); L(f"--desfazer cópia -> {d}; md5 de volta = o de antes: {md5(os.path.join(c, 'FiosLod.cs')) == m0}")
L("RESULTADO: " + ("TUDO OK" if ok_ap and r2 == 3 and not erros and r.returncode == 0 and d == 0 else "FALHOU"))
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8").write("\n".join(SAI) + "\n")
