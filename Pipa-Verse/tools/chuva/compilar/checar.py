# Compila Assembly-CSharp (+ Editor) FORA do Unity com as versões da pasta de espera, só para achar erro de sintaxe/tipo.
import re, os, sys, subprocess, glob
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
import os as _o
E = r"D:/Pipa Verse/Pipa-Verse/tools/chuva/" + _o.environ.get("ESPERA","espera")
U = r"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
OUT = r"D:/Pipa Verse/Pipa-Verse/tools/chuva/compilar"
def ler(csproj):
    s = open(os.path.join(P, csproj), encoding='utf-8').read()
    comp = [c.replace(chr(92), '/') for c in re.findall(r'<Compile Include="([^"]+)"', s)]
    refs = [h.replace(chr(92), '/') for h in re.findall(r'<HintPath>([^<]+)</HintPath>', s)]
    prefs = re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', s)
    defs = re.search(r'<DefineConstants>([^<]+)</DefineConstants>', s).group(1)
    return comp, refs, prefs, defs
def mapear(rel):
    rel = rel.replace(chr(92), '/')
    pre = 'Assets/PipaVerse/'
    if rel.startswith(pre):
        alt = os.path.join(E, rel[len(pre):])
        if not os.path.exists(alt) and rel[len(pre):].startswith('Editor/'): alt = os.path.join(E, rel[len(pre):])
        if os.path.exists(alt): return alt
    return os.path.join(P, rel)
def compilar(csproj, nome, extras_ref, editor):
    comp, refs, prefs, defs = ler(csproj)
    comp_set = set(comp)
    # .cs do jogo que o csproj (gerado antes) ainda não lista
    for f in glob.glob(os.path.join(P, 'Assets/PipaVerse/Scripts/**/*.cs'), recursive=True):
        rel = os.path.relpath(f, P).replace(chr(92), '/')
        ed = '/Editor/' in rel
        if ed == editor and rel not in comp_set: comp.append(rel); comp_set.add(rel)
    for f in glob.glob(os.path.join(E, 'Scripts/**/*.cs'), recursive=True):
        rel = 'Assets/PipaVerse/' + os.path.relpath(f, E).replace(chr(92), '/')
        ed = '/Editor/' in rel
        if ed == editor and rel not in comp_set: comp.append(rel); comp_set.add(rel)
    arqs = [mapear(c) for c in comp]
    arqs = [a for a in arqs if os.path.exists(a)]
    rs = refs + [os.path.join(P, 'Library/ScriptAssemblies', p.split('/')[-1].split(chr(92))[-1] + '.dll') for p in prefs] + extras_ref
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
    for l in erros[:40]: print(l)
    return os.path.join(OUT, nome + '.dll')
dll = compilar('Assembly-CSharp.csproj', 'Assembly-CSharp', [], False)
if '--editor' in sys.argv: compilar('Assembly-CSharp-Editor.csproj', 'Assembly-CSharp-Editor', [dll], True)
