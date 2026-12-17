# 25/11/2026 (JOGADOR-BIO): compila A SECO um script da fila rs (tools/ue/rs/*.cs) contra o Assembly-CSharp.dll do disco, com o Roslyn do próprio
# Unity, SEM abrir o editor — para o medidor não falhar na hora da trava (23:57: o jb_npcs.cs não compilou e a cadeia desfez tudo).
# Uso: python -I jb_seco_rs.py <script.cs> [<script2.cs> ...]   (o @ARG@ é trocado por "x")
import os, re, sys, subprocess
UNITY = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
CSC = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data\DotNetSdkRoslyn\csc.dll"
AQUI = os.path.dirname(os.path.abspath(__file__)); SAIDA = os.path.join(AQUI, "seco"); os.makedirs(SAIDA, exist_ok=True)
t = open(os.path.join(UNITY, "Assembly-CSharp-Editor.csproj" if os.path.exists(os.path.join(UNITY, "Assembly-CSharp-Editor.csproj")) else "Assembly-CSharp.csproj"), encoding="utf-8").read()
defs = re.search(r"<DefineConstants>([^<]+)</DefineConstants>", t).group(1)
refs = [r if os.path.isabs(r) else os.path.join(UNITY, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", t)]
refs = [r for r in refs if os.path.exists(r)]
for nome in ("Assembly-CSharp",) + tuple(re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', t)):
    d = os.path.join(UNITY, "Library", "ScriptAssemblies", nome + ".dll")
    if os.path.exists(d) and d not in refs: refs.append(d)
ruim = 0
for arq in sys.argv[1:]:
    fonte = open(arq, encoding="utf-8").read().replace("@ARG@", "x"); tmp = os.path.join(SAIDA, "rs_" + os.path.basename(arq)); open(tmp, "w", encoding="utf-8").write(fonte)
    rsp = os.path.join(SAIDA, "rs.rsp")
    with open(rsp, "w", encoding="utf-8") as w:
        w.write("-target:library\n-nologo\n-nostdlib+\n-langversion:9.0\n-warn:0\n" + f'-out:"{os.path.join(SAIDA, "rs.dll")}"\n-define:{defs}\n')
        for r in refs: w.write(f'-r:"{r}"\n')
        w.write(f'"{tmp}"\n')
    r = subprocess.run(["dotnet", CSC, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if "error" in l]
    print(os.path.basename(arq), "->", "0 erros" if not erros else f"{len(erros)} erro(s)")
    for l in erros[:8]: print("   ", l[-260:])
    ruim += len(erros)
sys.exit(1 if ruim else 0)
