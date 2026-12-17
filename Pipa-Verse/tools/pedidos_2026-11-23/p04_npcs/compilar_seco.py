# -*- coding: utf-8 -*-
"""
23/11/2026 (P04): compila a seco o Assembly-CSharp com o Roslyn do próprio Unity 6000.3.25f1, SEM abrir o Unity e SEM gravar em Assets.
Fontes = a lista do Assembly-CSharp.csproj (gerado pelo editor); cada arquivo do ensaio (pasta --ensaio, mesmo caminho relativo a
Assets/PipaVerse/Scripts) substitui o original. Referências = HintPaths do csproj + Library/ScriptAssemblies/<ProjectReference>.dll.
Saída em tools/pedidos_2026-11-23/p04_npcs/seco/ (dll descartável). Uso:
    python compilar_seco.py --ensaio <pasta_com_Scripts>    (ex.: ensaio/Scripts)
    python compilar_seco.py                                 (só o estado do disco, para comparar)
"""
import os, re, sys, subprocess

UNITY = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
CSC = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data\DotNetSdkRoslyn\csc.dll"
AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, "seco")

def main():
    ensaio = None
    if "--ensaio" in sys.argv: ensaio = os.path.abspath(sys.argv[sys.argv.index("--ensaio") + 1])
    t = open(os.path.join(UNITY, "Assembly-CSharp.csproj"), encoding="utf-8").read()
    fontes = [x for x in re.findall(r'<Compile Include="([^"]+)"', t)]
    defs = re.search(r"<DefineConstants>([^<]+)</DefineConstants>", t).group(1)
    refs = [r if os.path.isabs(r) else os.path.join(UNITY, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", t)]
    faltam = [r for r in refs if not os.path.exists(r)]
    if faltam: print("referências do csproj que não existem no disco (ignoradas):", len(faltam))
    refs = [r for r in refs if os.path.exists(r)]
    for pr in re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', t):
        d = os.path.join(UNITY, "Library", "ScriptAssemblies", pr + ".dll")
        if os.path.exists(d): refs.append(d)
    trocados = []
    lista = []
    base_scripts = "Assets\\PipaVerse\\Scripts\\"
    # 25/11 (P04): <ensaio>/_apagar.txt lista arquivos (relativos a Scripts) que o ensaio APAGA — saem da compilação
    apagar = set()
    if ensaio and os.path.exists(os.path.join(ensaio, "_apagar.txt")):
        apagar = {base_scripts + l.strip().replace("/", "\\") for l in open(os.path.join(ensaio, "_apagar.txt"), encoding="utf-8") if l.strip()}
    for f in fontes:
        if f in apagar: trocados.append(f + " (apagado)"); continue
        p = os.path.join(UNITY, f)
        if ensaio and f.startswith(base_scripts):
            e = os.path.join(ensaio, f[len(base_scripts):])
            if os.path.exists(e): p = e; trocados.append(f)
        lista.append(p)
    # arquivos NOVOS do ensaio (não existem no csproj)
    if ensaio:
        for raiz, _, arqs in os.walk(ensaio):
            for a in arqs:
                if not a.endswith(".cs"): continue
                rel = base_scripts + os.path.relpath(os.path.join(raiz, a), ensaio)
                if rel not in fontes: lista.append(os.path.join(raiz, a)); trocados.append(rel + " (novo)")
    os.makedirs(SAIDA, exist_ok=True)
    rsp = os.path.join(SAIDA, "seco.rsp")
    with open(rsp, "w", encoding="utf-8") as w:
        w.write("-target:library\n-nologo\n-nostdlib+\n-langversion:9.0\n-nowarn:0169,USG0001,CS0618,CS0414,CS0649\n-warn:0\n")
        w.write(f'-out:"{os.path.join(SAIDA, "seco.dll")}"\n')
        w.write(f'-define:{defs}\n')
        for r in refs: w.write(f'-r:"{r}"\n')
        for s in lista: w.write(f'"{s}"\n')
    print("trocados pelo ensaio:", trocados if trocados else "nenhum")
    r = subprocess.run(["dotnet", CSC, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if re.search(r"error CS\d+", l)]
    for l in erros[:40]: print(l)
    print(f"COMPILAÇÃO A SECO: {'OK, 0 erros' if r.returncode == 0 and not erros else f'{len(erros)} erros'} (código {r.returncode})")
    return 0 if r.returncode == 0 and not erros else 1

if __name__ == "__main__":
    sys.exit(main())
