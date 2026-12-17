# Pedido 11/12 (CORRETOR): compila Assembly-CSharp (+Editor) FORA do Unity com os .cs de Assets/PipaVerse de uma árvore qualquer
# (cópia de trabalho ou um commit extraído). Uso: python checar_cs.py <raiz_PipaVerse-Unity63> [--editor]
import re, os, sys, subprocess, glob
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
A = sys.argv[1].replace('\\', '/')
U = r"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'compilar')
os.makedirs(OUT, exist_ok=True)
def ler(csproj):
    s = open(os.path.join(P, csproj), encoding='utf-8').read()
    comp = [c.replace('\\', '/') for c in re.findall(r'<Compile Include="([^"]+)"', s)]
    refs = [h.replace('\\', '/') for h in re.findall(r'<HintPath>([^<]+)</HintPath>', s)]
    prefs = re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', s)
    defs = re.search(r'<DefineConstants>([^<]+)</DefineConstants>', s).group(1)
    return comp, refs, prefs, defs
def compilar(csproj, nome, extras, editor):
    comp, refs, prefs, defs = ler(csproj)
    arqs = [os.path.join(P, c) for c in comp if not c.startswith('Assets/PipaVerse/')]
    for f in glob.glob(os.path.join(A, 'Assets/PipaVerse/**/*.cs'), recursive=True):
        rel = os.path.relpath(f, A).replace('\\', '/')
        if ('/Editor/' in rel) == editor: arqs.append(f)
    arqs = [a for a in arqs if os.path.exists(a)]
    rs = refs + [os.path.join(P, 'Library/ScriptAssemblies', p.split('/')[-1].split('\\')[-1] + '.dll') for p in prefs] + extras
    rs = [r if os.path.isabs(r) else os.path.join(P, r) for r in rs]
    rsp = os.path.join(OUT, nome + '.rsp')
    with open(rsp, 'w', encoding='utf-8') as w:
        w.write('-target:library\n-nologo\n-nostdlib\n-langversion:9.0\n-unsafe\n-nowarn:0169,0414,0649,0618,0219,0168,0162,0067,0108\n')
        w.write(f'-out:"{os.path.join(OUT, nome + ".dll")}"\n-define:{defs}\n')
        for r in rs: w.write(f'-r:"{r}"\n')
        for a in arqs: w.write(f'"{a}"\n')
    r = subprocess.run([os.path.join(U, 'NetCoreRuntime/dotnet.exe'), os.path.join(U, 'DotNetSdkRoslyn/csc.dll'), '@' + rsp], capture_output=True, text=True, encoding='utf-8', errors='replace')
    erros = [l for l in r.stdout.splitlines() if ': error ' in l]
    print(nome, 'arquivos', len(arqs), 'erros', len(erros))
    for l in erros[:400]: print(l)
    return os.path.join(OUT, nome + '.dll')
dll = compilar('Assembly-CSharp.csproj', 'Assembly-CSharp', [], False)
if '--editor' in sys.argv: compilar('Assembly-CSharp-Editor.csproj', 'Assembly-CSharp-Editor', [dll], True)
