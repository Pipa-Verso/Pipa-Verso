# -*- coding: utf-8 -*-
# I08 (29/11/2026): compilação a seco dos scripts de editor i08_aplicar.cs e i08_desfazer.cs (cada um sozinho: os dois têm a classe
# Script, como pede o tools/rs.sh) com o csc do editor 6000.3.25f1, as referências do Assembly-CSharp e as dlls UnityEditor*.
# Rodar com a trava de compilação (mkdir tools/.trava_compilar ... rmdir).
import os, io, glob, subprocess, tempfile, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BASE = os.path.join(RAIZ, r"tools\pedidos_2026-11-23\p05_postes_fios\fios_lod_26-11\seco\seco.rsp")
refs = [l.rstrip("\n") for l in io.open(BASE, encoding="utf-8") if l.startswith(("-r:", "-define:", "-nostdlib", "-langversion", "-nowarn", "-unsafe"))]
refs += ['-r:"%s"' % f for f in glob.glob(os.path.join(U, r"Managed\UnityEngine\UnityEditor*.dll"))]
tem = set(); refs = [r for r in refs if not (r in tem or tem.add(r))]
sai = ["I08 compilar_i08.py " + datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S")]; ok = True
c = tempfile.mkdtemp(prefix="i08_")
for cs in ("i08_aplicar.cs", "i08_desfazer.cs", "i08b_aplicar.cs", "i08b_desfazer.cs", "i08c_aplicar.cs", "i08c_desfazer.cs"):
    rsp = os.path.join(c, cs + ".rsp")
    io.open(rsp, "w", encoding="utf-8").write("\n".join(["-target:library", "-nologo", "-warn:0", '-out:"%s"' % os.path.join(c, cs + ".dll")] + refs + ['"%s"' % os.path.join(AQUI, cs)]) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
    er = [l for l in (r.stdout + r.stderr).splitlines() if "error CS" in l]; ok &= r.returncode == 0 and not er
    sai.append(f"{cs}: csc {r.returncode}, {len(er)} error CS"); sai += ["  " + e for e in er[:20]]
sai.append("RESULTADO: " + ("TUDO OK" if ok else "FALHOU")); print("\n".join(sai))
io.open(os.path.join(AQUI, "compilacao_i08.txt"), "w", encoding="utf-8").write("\n".join(sai) + "\n")
