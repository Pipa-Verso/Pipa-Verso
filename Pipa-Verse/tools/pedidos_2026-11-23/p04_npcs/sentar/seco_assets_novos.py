# 26/11/2026 (P04 SENTAR): compila A SECO, sem abrir o editor, os .cs do patch (ja com a cadeia de patches aplicada numa pasta fora de Assets),
# com o Roslyn do proprio Unity, contra o Assembly-CSharp.dll do disco (o mesmo metodo do jb_seco_rs.py do agente do andar).
# Os tipos dos arquivos compilados existem tambem na dll: o compilador usa os do fonte (aviso CS0436, desligado). Membros "internal" de OUTRAS
# classes da dll dariam CS0122 falso; se aparecer, e dito na saida.
# Uso: python -I seco_assets.py <pasta com os .cs>   -> sai 0 com 0 erro
import glob, os, re, subprocess, sys

UNITY = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
CSC = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data\DotNetSdkRoslyn\csc.dll"
pasta = os.path.abspath(sys.argv[1])
t = open(os.path.join(UNITY, "Assembly-CSharp.csproj"), encoding="utf-8").read()
defs = re.search(r"<DefineConstants>([^<]+)</DefineConstants>", t).group(1)
refs = [r if os.path.isabs(r) else os.path.join(UNITY, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", t)]
refs = [r for r in refs if os.path.exists(r)]
for nome in ("Assembly-CSharp",) + tuple(re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', t)):
    d = os.path.join(UNITY, "Library", "ScriptAssemblies", nome + ".dll")
    if os.path.exists(d) and d not in refs:
        refs.append(d)
meus = {os.path.basename(f): f for f in sorted(glob.glob(os.path.join(pasta, "*.cs"))) if not f.endswith("_c.cs")}
# 26/11: compilar so os 5 contra a dll dava erro FALSO de conversao (Morador do fonte x Morador da dll). Agora compila o Assembly-CSharp INTEIRO
# (lista <Compile Include> do csproj), trocando os arquivos de mesmo nome pelos da pasta, e SEM referenciar o Assembly-CSharp.dll.
todos = [c if os.path.isabs(c) else os.path.join(UNITY, c) for c in re.findall(r'<Compile Include="([^"]+)"', t)]
fontes, trocados = [], []
for c in todos:
    n = os.path.basename(c)
    if n in meus and ("PipaVerse" in c.replace("/", os.sep).split(os.sep)):
        fontes.append(meus[n]); trocados.append(n)
    else:
        fontes.append(c)
fontes += [f for n, f in meus.items() if n not in trocados]   # 26/11: arquivos novos da pasta entram também
refs = [r for r in refs if os.path.basename(r) != "Assembly-CSharp.dll"]
print("trocados:", ", ".join(trocados), "| fontes do projeto:", len(todos))
rsp = os.path.join(pasta, "seco.rsp")
with open(rsp, "w", encoding="utf-8") as w:
    w.write("-target:library\n-nologo\n-nostdlib+\n-langversion:9.0\n-warn:0\n-unsafe+\n" + f'-out:"{os.path.join(pasta, "seco.dll")}"\n-define:{defs}\n')
    for r in refs:
        w.write(f'-r:"{r}"\n')
    for f in fontes:
        w.write(f'"{f}"\n')
r = subprocess.run(["dotnet", CSC, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
erros = [l for l in (r.stdout + r.stderr).splitlines() if "error CS" in l or "error :" in l]
print(f"{len(fontes)} arquivos contra {len(refs)} referencias ->", "0 erros" if not erros else f"{len(erros)} erro(s)")
for l in erros[:12]:
    print("   ", l[-300:].encode("ascii", "replace").decode())
sys.exit(1 if erros else 0)
