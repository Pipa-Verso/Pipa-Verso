# T7 12/12: versão do Assembly-CSharp-Editor (pastas Editor fora de .asmdef), com o Assembly-CSharp compilado por compilar.py (t7_teste.dll).
# Compila o Assembly-CSharp FORA do Unity (csc do próprio Unity) para conferir 0 error CS antes de tocar em Assets.
# uso: python compilar.py <raiz_Assets_alternativa_ou_-> [lista_de_substituicoes.txt]
#  substituições: linhas "caminho_relativo_a_Assets|arquivo_novo" (arquivo_novo vazio = apagado)
import os, re, sys, subprocess
sys.stdout.reconfigure(encoding="utf-8")
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
U = r"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
cs = open(os.path.join(P, "Assembly-CSharp-Editor.csproj"), encoding="utf-8").read()
defs = re.search(r"<DefineConstants>(.*?)</DefineConstants>", cs).group(1)
refs = re.findall(r"<HintPath>(.*?)</HintPath>", cs)
prefs = re.findall(r'<ProjectReference Include="(.*?)\.csproj"', cs)
refs = [r_ if os.path.isabs(r_) else os.path.join(P, r_) for r_ in refs]
refs += [os.path.join(os.environ.get("TEMP","."), "t7_teste.dll") if p == "Assembly-CSharp" else os.path.join(P, "Library", "ScriptAssemblies", p + ".dll") for p in prefs]
# arquivos: todo .cs de Assets fora de pasta Editor e fora de pastas com .asmdef
asm_dirs = set()
for r, d, fs in os.walk(os.path.join(P, "Assets")):
    if any(f.endswith(".asmdef") or f.endswith(".asmref") for f in fs): asm_dirs.add(os.path.normpath(r))
def em_asm(p):
    p = os.path.normpath(os.path.dirname(p))
    while len(p) > len(P):
        if p in asm_dirs: return True
        p = os.path.dirname(p)
    return False
fontes = {}
for r, d, fs in os.walk(os.path.join(P, "Assets")):
    partes = os.path.normpath(r).split(os.sep)
    if "Editor" not in partes: continue
    for f in fs:
        if f.endswith(".cs"):
            a = os.path.join(r, f)
            if em_asm(a): continue
            fontes[os.path.relpath(a, os.path.join(P, "Assets")).replace("\\", "/")] = a
subs = sys.argv[1] if len(sys.argv) > 1 else None
if subs:
    for l in open(subs, encoding="utf-8"):
        l = l.strip()
        if not l or l.startswith("#"): continue
        rel, novo = l.split("|")
        if "/Editor/" not in "/" + rel: continue
        if novo: fontes[rel] = novo
        else: fontes.pop(rel, None)
rsp = os.path.join(os.path.dirname(os.path.abspath(__file__)), "csc_editor.rsp")
with open(rsp, "w", encoding="utf-8") as w:
    w.write("-nologo -target:library -nostdlib+ -langversion:9.0 -nowarn:0169,0649,0414,0618,0219,0168,0162,0067,0108,0114,0105 -warn:0\n")
    w.write(f"-define:{defs}\n-out:{os.path.join(os.environ.get('TEMP','.'),'t7_teste_editor.dll')}\n")
    for r_ in refs: w.write(f'-r:"{r_}"\n')
    for a in sorted(fontes.values()): w.write(f'"{a}"\n')
out = subprocess.run([os.path.join(U, "NetCoreRuntime", "dotnet.exe"), os.path.join(U, "DotNetSdkRoslyn", "csc.dll"), "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
erros = [l for l in (out.stdout + out.stderr).splitlines() if "error CS" in l]
print(f"fontes {len(fontes)} refs {len(refs)} | error CS: {len(erros)}")
open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "erros_editor.txt"), "w", encoding="utf-8").write("\n".join(erros))
for e in erros[:60]: print(e)
