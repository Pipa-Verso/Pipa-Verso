"""Confere se os scripts do jogo compilam, sem abrir o Unity e sem gravar nada no projeto.

Lê a lista de arquivos e bibliotecas do Assembly-CSharp.csproj (gerado pelo próprio Unity), monta um projeto igual na pasta
de trabalho (fora do projeto do Unity) e compila com o dotnet. Os arquivos em tools/online/unity_diarias/Assets/... entram no
lugar dos de mesmo caminho em Assets/... (ou são acrescentados, se forem novos). Assim dá para conferir a mudança antes de ela ir
para o Assets na janela combinada.

Uso: python conferir_compilacao.py <pasta_de_trabalho> [--sem-mudancas]
"""
import re, sys, pathlib, subprocess, html

AQUI = pathlib.Path(__file__).resolve().parent
UNITY = AQUI.parents[2] / "PipaVerse-Unity63"
MUDANCAS = AQUI / "Assets"
TRAB = pathlib.Path(sys.argv[1])
SEM = "--sem-mudancas" in sys.argv

proj = (UNITY / "Assembly-CSharp.csproj").read_text(encoding="utf-8")
defs = re.search(r"<DefineConstants>(.*?)</DefineConstants>", proj).group(1)
arquivos = [html.unescape(m) for m in re.findall(r'<Compile Include="([^"]+)"', proj)]
dicas = [html.unescape(m) for m in re.findall(r"<HintPath>([^<]+)</HintPath>", proj)]
projetos = re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', proj)

compilar = {}
for a in arquivos:
    compilar[a.replace("\\", "/")] = UNITY / a.replace("\\", "/")
trocados, novos = [], []
if not SEM and MUDANCAS.exists():
    for f in MUDANCAS.rglob("*.cs"):
        rel = "Assets/" + f.relative_to(MUDANCAS).as_posix()
        (trocados if rel in compilar else novos).append(rel)
        compilar[rel] = f

refs = [d if pathlib.Path(d).is_absolute() else str(UNITY / d.replace("\\", "/")) for d in dicas]
for p in projetos:
    dll = UNITY / "Library" / "ScriptAssemblies" / (p + ".dll")
    if dll.exists(): refs.append(str(dll))
    else: print("aviso: sem dll de", p)

TRAB.mkdir(parents=True, exist_ok=True)
itens = "\n".join(f'    <Compile Include="{html.escape(str(c))}" />' for c in compilar.values())
referencias = "\n".join(f'    <Reference Include="{pathlib.Path(r).stem}"><HintPath>{html.escape(r)}</HintPath><Private>false</Private></Reference>' for r in refs)
(TRAB / "Conferir.csproj").write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <DisableImplicitFrameworkReferences>true</DisableImplicitFrameworkReferences>
    <NoStdLib>true</NoStdLib>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <DefineConstants>{defs}</DefineConstants>
    <NoWarn>0169;0414;0649;0618;0219;0162;0168;0067;0108;0114;8632;CS8981;CS0436</NoWarn>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <AssemblyName>ConferirPipaVerse</AssemblyName>
    <OutputPath>saida</OutputPath>
  </PropertyGroup>
  <ItemGroup>
{itens}
  </ItemGroup>
  <ItemGroup>
{referencias}
  </ItemGroup>
</Project>
""", encoding="utf-8")
print(f"{len(compilar)} arquivos ({len(trocados)} trocados, {len(novos)} novos), {len(refs)} referências")
for t in trocados: print("  trocado:", t)
for n in novos: print("  novo:", n)
r = subprocess.run(["dotnet", "build", str(TRAB / "Conferir.csproj"), "-nologo", "-v:q", "-clp:ErrorsOnly"], capture_output=True, text=True, encoding="utf-8", errors="replace")
erros = sorted(set(l.strip() for l in r.stdout.splitlines() if ": error " in l))
for e in erros[:60]: print(e)
print("RESULTADO:", "compila sem erros" if r.returncode == 0 else f"{len(erros)} erros")
sys.exit(r.returncode)
