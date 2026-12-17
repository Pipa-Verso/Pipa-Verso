# -*- coding: utf-8 -*-
"""
24/11/2026 (P10): compila a seco o script de medida tools/ue/rs/p10_mem.cs com o Roslyn do próprio Unity 6000.3.25f1, SEM abrir o
Unity e SEM gravar em Assets. Referências = HintPaths do Assembly-CSharp-Editor.csproj + as dlls já compiladas pelo editor em
Library/ScriptAssemblies (Assembly-CSharp.dll = o jogo como o editor compilou por último). O @ARG@ fica como texto (o rs.sh troca).
Saída descartável em seco/. Recusa com tools/.PARAR_MEMORIA. Uso:  python compilar_seco.py [outro_script.cs ...]
"""
import os, re, sys, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
UNITY = os.path.join(RAIZ, "PipaVerse-Unity63")
CSC = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data\DotNetSdkRoslyn\csc.dll"
AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, "seco")


def main():
    if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")):
        print("RECUSADO: tools/.PARAR_MEMORIA existe"); return 4
    fontes = sys.argv[1:] or [os.path.join(RAIZ, "tools", "ue", "rs", "p10_mem.cs")]
    t = open(os.path.join(UNITY, "Assembly-CSharp-Editor.csproj"), encoding="utf-8").read()
    defs = re.search(r"<DefineConstants>([^<]+)</DefineConstants>", t).group(1)
    refs = [r if os.path.isabs(r) else os.path.join(UNITY, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", t)]
    refs = [r for r in refs if os.path.exists(r)]
    for pr in re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', t):
        d = os.path.join(UNITY, "Library", "ScriptAssemblies", pr + ".dll")
        if os.path.exists(d): refs.append(d)
    jogo = os.path.join(UNITY, "Library", "ScriptAssemblies", "Assembly-CSharp.dll")
    if jogo not in refs and os.path.exists(jogo): refs.append(jogo)
    os.makedirs(SAIDA, exist_ok=True)
    pior = 0
    for f in fontes:
        nome = os.path.splitext(os.path.basename(f))[0]
        rsp = os.path.join(SAIDA, nome + ".rsp")
        with open(rsp, "w", encoding="utf-8") as w:
            w.write("-target:library\n-nologo\n-nostdlib+\n-langversion:9.0\n-nowarn:0169,USG0001,CS0618,CS0414,CS0649\n-warn:0\n")
            w.write('-out:"%s"\n' % os.path.join(SAIDA, nome + ".dll"))
            w.write("-define:%s\n" % defs)
            for r in refs: w.write('-r:"%s"\n' % r)
            w.write('"%s"\n' % f)
        r = subprocess.run(["dotnet", CSC, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
        erros = [l for l in (r.stdout + r.stderr).splitlines() if re.search(r"error CS\d+", l)]
        for l in erros[:40]: print(l)
        ok = r.returncode == 0 and not erros
        if not ok and not erros: print((r.stdout + r.stderr)[:2000])
        print("COMPILAÇÃO A SECO de %s (%d referências): %s (código %d)" % (os.path.basename(f), len(refs), "OK, 0 erros" if ok else "%d erros" % len(erros), r.returncode))
        pior = max(pior, 0 if ok else 1)
    return pior


if __name__ == "__main__":
    sys.exit(main())
