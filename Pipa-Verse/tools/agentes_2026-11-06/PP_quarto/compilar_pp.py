import re, os, glob, subprocess, sys
root = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
scratch = os.path.dirname(os.path.abspath(__file__))
NOVO = os.path.join(scratch, "novo")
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
rsp = os.path.join(scratch, "a.rsp")
with open(rsp, "w", encoding="utf-8") as f:
    f.write("-nologo -nostdlib+ -target:library -langversion:9.0 -unsafe+ -nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0168,CS0067,CS0108,CS0114\n")
    f.write('-out:"%s"\n' % os.path.join(scratch, "teste.dll"))
    f.write('-define:"%s"\n' % defs)
    for r in refs: f.write('-r:"%s"\n' % r.replace("\\", "/"))
    for s in srcs:
        p = os.path.join(root, s)
        rel = s.replace("\\", "/")
        pre = "Assets/PipaVerse/Scripts/"
        if rel.startswith(pre) and os.path.exists(os.path.join(NOVO, rel[len(pre):])): p = os.path.join(NOVO, rel[len(pre):])
        if os.path.exists(p): f.write('"%s"\n' % p.replace("\\", "/"))
with open(rsp, "a", encoding="utf-8") as f:
    for g in glob.glob(os.path.join(NOVO, "**/*.cs"), recursive=True):
        rel = os.path.relpath(g, NOVO).replace(os.sep, "/")
        if not os.path.exists(os.path.join(root, "Assets/PipaVerse/Scripts", rel)): f.write('"%s"' % g.replace(os.sep, "/") + chr(10))
csc = glob.glob(r"C:/Program Files/dotnet/sdk/*/Roslyn/bincore/csc.dll")[0]
r = subprocess.run(["dotnet", "exec", csc, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
out = r.stdout + r.stderr
errs = [l for l in out.splitlines() if "error CS" in l]
print("exit", r.returncode, "errors", len(errs))
for l in errs[:60]: print(l)
