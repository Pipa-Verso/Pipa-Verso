"""Confere se os scripts do jogo compilam com a camada online por cima, sem abrir o Unity e sem gravar nada no projeto.

Cópia adaptada de tools/online/unity/conferir_compilacao.py (01/12/2026, Modo História × Modo Online). Lê a lista de arquivos e bibliotecas do
Assembly-CSharp.csproj (gerado pelo próprio Unity, só leitura), monta um projeto igual numa pasta de trabalho FORA do
projeto do Unity e compila com o dotnet. Os .cs de tools/online/modos/novo/Assets/... entram no lugar dos de mesmo caminho em
Assets/... (ou são acrescentados, se forem novos).

Caminhos antigos: se o csproj citar o projeto no lugar antigo (C:\\Users\\Usuário\\Documents\\...\\PipaVerse-Unity63),
o caminho é trocado aqui pelo lugar de hoje (D:\\Pipa Verse\\Pipa-Verse\\PipaVerse-Unity63). O csproj não é alterado.

Uso: python conferir_compilacao.py [pasta_de_trabalho] [--sem-mudancas]
     (pasta padrão: tools/online/modos/_conferir, fora do Assets do projeto)
"""
import re, sys, pathlib, subprocess, html

AQUI = pathlib.Path(__file__).resolve().parent
UNITY = AQUI.parents[2] / "PipaVerse-Unity63"
MUDANCAS = AQUI / "novo" / "Assets"
args = [a for a in sys.argv[1:] if not a.startswith("--")]
TRAB = pathlib.Path(args[0]) if args else AQUI / "_conferir"
SEM = "--sem-mudancas" in sys.argv

# prefixo antigo do projeto -> lugar de hoje
ANTIGO = re.compile(r"^[A-Za-z]:\\Users\\[^\\]+\\Documents\\(?:.*\\)?PipaVerse-Unity63\\", re.IGNORECASE)


def consertar(caminho: str) -> str:
    """Troca o lugar antigo do projeto pelo atual; deixa os outros caminhos como estão."""
    return ANTIGO.sub(str(UNITY).replace("\\", "\\\\") + "\\\\", caminho)


def absoluto(caminho: str) -> pathlib.Path:
    c = consertar(caminho)
    p = pathlib.Path(c)
    return p if p.is_absolute() else UNITY / c.replace("\\", "/")


proj = (UNITY / "Assembly-CSharp.csproj").read_text(encoding="utf-8")
defs = re.search(r"<DefineConstants>(.*?)</DefineConstants>", proj).group(1)
arquivos = [html.unescape(m) for m in re.findall(r'<Compile Include="([^"]+)"', proj)]
dicas = [html.unescape(m) for m in re.findall(r"<HintPath>([^<]+)</HintPath>", proj)]
projetos = re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', proj)
consertados = sum(1 for x in arquivos + dicas if ANTIGO.match(x))

compilar, sumidos = {}, []
for a in arquivos:
    rel = consertar(a).replace("\\", "/")
    p = absoluto(a)
    if not p.exists():
        sumidos.append(rel)
        continue
    compilar[rel] = p
trocados, novos = [], []
if not SEM and MUDANCAS.exists():
    for f in sorted(MUDANCAS.rglob("*.cs")):
        rel = "Assets/" + f.relative_to(MUDANCAS).as_posix()
        (trocados if rel in compilar else novos).append(rel)
        compilar[rel] = f

refs = []
for d in dicas:
    p = absoluto(d)
    if p.exists(): refs.append(str(p))
    else: print("aviso: referência não encontrada:", p)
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
print(f"{len(compilar)} arquivos ({len(trocados)} trocados, {len(novos)} novos), {len(refs)} referências, "
      f"{consertados} caminhos antigos consertados, {len(sumidos)} citados no csproj e ausentes no disco")
for s in sumidos[:20]: print("  ausente (fora da compilação):", s)
for t in trocados: print("  trocado:", t)
for n in novos: print("  novo:", n)
r = subprocess.run(["dotnet", "build", str(TRAB / "Conferir.csproj"), "-nologo", "-v:q", "-clp:ErrorsOnly"],
                   capture_output=True, text=True, encoding="utf-8", errors="replace")
erros = sorted(set(l.strip() for l in r.stdout.splitlines() if ": error " in l))
for e in erros[:60]: print(e)
print("RESULTADO:", "compila sem erros (0 erros)" if r.returncode == 0 else f"{len(erros)} erros")
sys.exit(r.returncode)
