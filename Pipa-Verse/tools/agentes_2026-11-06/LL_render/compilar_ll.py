# agente LL 06/11/2026 — compila o Assembly-CSharp fora do editor (cópia do compilar.py) trocando os arquivos pelos de LL_render/novo
# (mesmo caminho relativo a Assets/PipaVerse/Scripts; arquivo novo entra também). Uso: python compilar_ll.py [raiz do projeto]
import re, os, glob, subprocess, sys
root = sys.argv[1] if len(sys.argv) > 1 else r"D:/Pipa Verse/PipaVerse-Web"
novo = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/LL_render/novo"
scratch = r"C:/Users/USURIO~2/AppData/Local/Temp/claude/9755f735e9a4ba49/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/ll_comp"
os.makedirs(scratch, exist_ok=True)
x = open(os.path.join(root, "Assembly-CSharp.csproj"), encoding="utf-8-sig").read()
defs = re.search(r"<DefineConstants>(.*?)</DefineConstants>", x).group(1)
srcs = [s.replace("\\", "/") for s in re.findall(r'<Compile Include="([^"]+)"', x)]
listed = set(os.path.normcase(os.path.join(root, s)) for s in srcs)
for f in glob.glob(os.path.join(root, "Assets/PipaVerse/**/*.cs"), recursive=True):
    n = os.path.normcase(f)
    if n not in listed and "/Editor/" not in f.replace("\\", "/"):
        srcs.append(os.path.relpath(f, root).replace("\\", "/"))
ov = {}
for f2 in glob.glob(os.path.join(novo, "**/*.cs"), recursive=True):
    rel = os.path.relpath(f2, novo).replace("\\", "/")
    ov[os.path.normcase(os.path.join(root, "Assets/PipaVerse/Scripts", rel))] = f2
refs = [r if os.path.isabs(r) else os.path.join(root, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", x)]
for pr in re.findall(r'<ProjectReference Include="([^"]+)"', x):
    name = os.path.splitext(os.path.basename(pr))[0]
    d = os.path.join(root, "Library/ScriptAssemblies", name + ".dll")
    if os.path.exists(d): refs.append(d)
rsp = os.path.join(scratch, "a.rsp")
usados = set()
with open(rsp, "w", encoding="utf-8") as f:
    f.write("-nologo -nostdlib+ -target:library -langversion:9.0 -unsafe+ -nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0168,CS0067,CS0108,CS0114\n")
    f.write('-out:"%s"\n' % os.path.join(scratch, "teste.dll"))
    f.write('-define:"%s"\n' % defs)
    for r in refs: f.write('-r:"%s"\n' % r.replace("\\", "/"))
    for s in srcs:
        p = os.path.join(root, s)
        k = os.path.normcase(p)
        if k in ov: usados.add(k); p = ov[k]
        if os.path.exists(p): f.write('"%s"\n' % p.replace("\\", "/"))
    for k, v in ov.items():
        if k not in usados: f.write('"%s"\n' % v.replace("\\", "/"))
csc = glob.glob(r"C:/Program Files/dotnet/sdk/*/Roslyn/bincore/csc.dll")[0]
r = subprocess.run(["dotnet", "exec", csc, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
out = r.stdout + r.stderr
errs = [l for l in out.splitlines() if "error CS" in l]
print("raiz", root, "trocados", len(ov), "exit", r.returncode, "errors", len(errs))
for l in errs[:60]: print(l)
