# Compila scripts de prova (tools/ue/rs/*.cs) fora do editor, com o Roslyn do dotnet, contra o Assembly-CSharp.dll atual da Library
# e as referências do Assembly-CSharp.csproj (UnityEngine/UnityEditor/InputSystem...). Não toca no Unity nem em Assets.
# Uso: python compilar_prova.py <arquivo.cs> [<arquivo.cs> ...]   (cada um compilado sozinho)
import re, os, glob, subprocess, sys, tempfile
root = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
x = open(os.path.join(root, "Assembly-CSharp.csproj"), encoding="utf-8-sig").read()
defs = re.search(r"<DefineConstants>(.*?)</DefineConstants>", x).group(1)
refs = [r if os.path.isabs(r) else os.path.join(root, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", x)]
for pr in re.findall(r'<ProjectReference Include="([^"]+)"', x):
    d = os.path.join(root, "Library/ScriptAssemblies", os.path.splitext(os.path.basename(pr))[0] + ".dll")
    if os.path.exists(d): refs.append(d)
refs.append(os.path.join(root, "Library/ScriptAssemblies/Assembly-CSharp.dll"))
csc = glob.glob(r"C:/Program Files/dotnet/sdk/*/Roslyn/bincore/csc.dll")[0]
tmp = tempfile.mkdtemp(prefix="prova_comp_")
total = 0
for src in sys.argv[1:]:
    rsp = os.path.join(tmp, "a.rsp")
    with open(rsp, "w", encoding="utf-8") as f:
        f.write("-nologo -nostdlib+ -target:library -langversion:9.0 -unsafe+ -nowarn:CS0618,CS0414,CS0649,CS0169,CS0219,CS0162,CS0168,CS0067,CS0108,CS0114\n")
        f.write('-out:"%s"\n' % os.path.join(tmp, "p.dll").replace("\\", "/"))
        f.write('-define:"%s"\n' % defs)
        for r in refs:
            if os.path.exists(r): f.write('-r:"%s"\n' % r.replace("\\", "/"))
        f.write('"%s"\n' % src.replace("\\", "/"))
    r = subprocess.run(["dotnet", "exec", csc, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
    errs = [l for l in (r.stdout + r.stderr).splitlines() if "error CS" in l]
    total += len(errs)
    print(os.path.basename(src), "erros", len(errs))
    for l in errs[:20]: print("  ", l)
sys.exit(1 if total else 0)
