# bug1d: compila a seco o Assembly-CSharp-Editor da CÓPIA (lista do Unity em Library/Bee/1900b0aE.dag) com WebCirurgia.cs,
# WebSetoresCenas.cs corrigidos e WebReporColisorChao.cs novo. Saída numa pasta temporária; nada gravado na cópia. -> compilacao.txt
import os, io, subprocess, tempfile, datetime, sys
C = r"D:\Pipa Verse\PipaVerse-Web"; U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
AQUI = os.path.dirname(os.path.abspath(__file__)); PARAR = r"D:\Pipa Verse\Pipa-Verse\tools\.PARAR_MEMORIA"
if os.path.exists(PARAR): print("RECUSADO: .PARAR_MEMORIA"); sys.exit(4)
t = tempfile.mkdtemp(prefix="bug1d_")
out = []; out_falta = []
for l in io.open(os.path.join(C, r"Library\Bee\artifacts\1900b0aE.dag\Assembly-CSharp-Editor.rsp"), encoding="utf-8-sig").read().splitlines():
    if l.startswith(("-analyzer:", "/additionalfile:", "-refout:", "-out:")): continue
    if l.startswith('-r:') and not os.path.isabs(l[3:].strip('"')) and not os.path.exists(os.path.join(C, l[3:].strip('"'))): out_falta.append(l); continue
    if l.startswith('"') and l.endswith('.cs"') and not os.path.exists(os.path.join(C, l.strip('"'))): out_falta.append(l); continue
    out.append(l)
novo = '"Assets/WebOtimizar/Editor/WebReporColisorChao.cs"'
if novo not in out: out.append(novo)
out.append('-out:"%s"' % os.path.join(t, "ed.dll"))
rsp = os.path.join(t, "ed.rsp"); io.open(rsp, "w", encoding="utf-8").write("\n".join(out) + "\n")
r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=C, capture_output=True, text=True, encoding="utf-8", errors="replace")
erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
nossos = [l for l in (r.stdout + r.stderr).splitlines() if ("WebCirurgia" in l or "WebSetoresCenas" in l or "WebReporColisorChao" in l) and ": warning " in l]
txt = ["bug1d compilação a seco (Assembly-CSharp-Editor da cópia) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"),
       "  %s: %d erros, código de saída %d" % ("OK" if not erros and r.returncode == 0 else "FALHA", len(erros), r.returncode)] + ["    " + l[:300] for l in erros[:20]] + \
      ["  fontes da lista do Bee que não existem mais (fora): %d %s" % (len(out_falta), " ".join(out_falta)[:300]), "  avisos nos 3 arquivos: %d" % len(nossos)] + ["    " + l[:300] for l in nossos[:10]]
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8").write("\n".join(txt) + "\n"); print("\n".join(txt))
sys.exit(1 if erros or r.returncode else 0)
