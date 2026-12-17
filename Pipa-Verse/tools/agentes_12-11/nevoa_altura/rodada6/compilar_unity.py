# nevoa_altura: compila os .cs passados JUNTOS num assembly só (Roslyn do dotnet), contra o Assembly-CSharp.dll atual da Library e
# as referências do Assembly-CSharp.csproj (base: t04_nado/rodada2/compilar_prova.py). Não toca no Unity nem em Assets.
# Os tipos do arquivo passado substituem os do Assembly-CSharp (aviso CS0436, não erro). Uso: python compilar.py a.cs [b.cs ...]
import re, os, glob, subprocess, sys, tempfile
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
root = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
x = open(os.path.join(root, "Assembly-CSharp.csproj"), encoding="utf-8-sig").read()
defs = re.search(r"<DefineConstants>(.*?)</DefineConstants>", x).group(1)
refs = [r if os.path.isabs(r) else os.path.join(root, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", x)]
for pr in re.findall(r'<ProjectReference Include="([^"]+)"', x):
    d = os.path.join(root, "Library/ScriptAssemblies", os.path.splitext(os.path.basename(pr))[0] + ".dll")
    if os.path.exists(d): refs.append(d)
refs.append(os.path.join(root, "Library/ScriptAssemblies/Assembly-CSharp.dll"))
csc = r"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data/DotNetSdkRoslyn/csc.dll"
tmp = tempfile.mkdtemp(prefix="nevoa_comp_")
rsp = os.path.join(tmp, "a.rsp")
with open(rsp, "w", encoding="utf-8") as f:
    f.write("-nologo -nostdlib+ -target:library -langversion:9.0 -unsafe+ -nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0168,CS0067,CS0108,CS0114,CS0436\n")
    f.write('-out:"%s"\n' % os.path.join(tmp, "p.dll").replace("\\", "/"))
    f.write('-define:"%s"\n' % defs)
    for r in refs:
        if os.path.exists(r): f.write('-r:"%s"\n' % r.replace("\\", "/"))
    for src in sys.argv[1:]: f.write('"%s"\n' % src.replace("\\", "/"))
r = subprocess.run(["dotnet", "exec", csc, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
errs = [l for l in (r.stdout + r.stderr).splitlines() if "error CS" in l]
print(" + ".join(os.path.basename(s) for s in sys.argv[1:]), "erros", len(errs))
for l in errs[:20]: print("  ", l)
sys.exit(1 if errs else 0)
