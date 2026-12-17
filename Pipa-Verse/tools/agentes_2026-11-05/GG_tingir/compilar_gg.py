import re, os, glob, subprocess, sys
root = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
scratch = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/GG_tingir/compilar_tmp"; os.makedirs(scratch, exist_ok=True)
x = open(os.path.join(root, "Assembly-CSharp.csproj"), encoding="utf-8-sig").read()
defs = re.search(r"<DefineConstants>(.*?)</DefineConstants>", x).group(1)
srcs = [s.replace("\\", "/") for s in re.findall(r'<Compile Include="([^"]+)"', x)]
# arquivos novos ainda fora do csproj
listed = set(os.path.normcase(os.path.join(root, s)) for s in srcs)
for f in glob.glob(os.path.join(root, "Assets/PipaVerse/**/*.cs"), recursive=True):
    n = os.path.normcase(f)
    if n not in listed and "/Editor/" not in f.replace("\\", "/"):
        srcs.append(os.path.relpath(f, root).replace("\\", "/"))
refs = [r if os.path.isabs(r) else os.path.join(root, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", x)]
for pr in re.findall(r'<ProjectReference Include="([^"]+)"', x):
    name = os.path.splitext(os.path.basename(pr))[0]
    d = os.path.join(root, "Library/ScriptAssemblies", name + ".dll")
    if os.path.exists(d): refs.append(d)
NOVO = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/GG_tingir/novo"
troca = {os.path.normcase(os.path.join(root, "Assets/PipaVerse/Scripts/Avatar", f)): os.path.join(NOVO, f) for f in os.listdir(NOVO) if f.endswith(".cs")}
srcs = [troca.pop(os.path.normcase(os.path.join(root, s)), s) for s in srcs] + list(troca.values())
rsp = os.path.join(scratch, "a.rsp")
with open(rsp, "w", encoding="utf-8") as f:
    f.write("-nologo -nostdlib+ -target:library -langversion:9.0 -unsafe+ -nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0168,CS0067,CS0108,CS0114\n")
    f.write('-out:"%s"\n' % os.path.join(scratch, "teste.dll"))
    f.write('-define:"%s"\n' % defs)
    for r in refs: f.write('-r:"%s"\n' % r.replace("\\", "/"))
    for s in srcs:
        p = s if os.path.isabs(s) else os.path.join(root, s)
        if os.path.exists(p): f.write('"%s"\n' % p.replace("\\", "/"))
csc = glob.glob(r"C:/Program Files/dotnet/sdk/*/Roslyn/bincore/csc.dll")[0]
r = subprocess.run(["dotnet", "exec", csc, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
out = r.stdout + r.stderr
errs = [l for l in out.splitlines() if "error CS" in l]
print("exit", r.returncode, "errors", len(errs))
for l in errs[:60]: print(l)
