# -*- coding: utf-8 -*-
"""
24/11/2026 (P10): PROVA fora do Unity dos patches do aplicar.py, tudo em CÓPIA (ensaio/Scripts), nada gravado no jogo.
 1. copia StreamingSetores.cs e Missao.cs do disco para ensaio/Scripts
 2. --conferir, --aplicar (A,B,C), 2º --aplicar recusado
 3. compila a seco o Assembly-CSharp inteiro (lista do Assembly-CSharp.csproj, Roslyn do Unity 6000.3.25f1) com os 2 arquivos
    trocados + TesteLeve.cs novo; e cada parte sozinha (A, B, C)
 4. compila os scripts de editor p10_mem.cs e p10_leve.cs contra o assembly do jogo
 5. --desfazer -> md5 igual ao do disco; TesteLeve.cs apagado
Grava prova.txt. Recusa com tools/.PARAR_MEMORIA.
"""
import os, re, sys, io, shutil, subprocess, hashlib, datetime

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
UNITY = os.path.join(RAIZ, "PipaVerse-Unity63")
SCRIPTS = os.path.join(UNITY, "Assets", "PipaVerse", "Scripts")
CSC = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data\DotNetSdkRoslyn\csc.dll"
AQUI = os.path.dirname(os.path.abspath(__file__))
ENS = os.path.join(AQUI, "ensaio", "Scripts"); SECO = os.path.join(AQUI, "seco")
ARQS = [os.path.join("Mundo", "StreamingSetores.cs"), os.path.join("Demo", "Missao.cs")]
LOG = []


def L(s):
    LOG.append(s); sys.stdout.buffer.write((s + "\n").encode("utf-8", "replace"))


def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()


def py(*a):
    r = subprocess.run([sys.executable, os.path.join(AQUI, "aplicar.py")] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace")
    return r.returncode, (r.stdout + r.stderr).strip()


def copiar():
    shutil.rmtree(os.path.join(AQUI, "ensaio"), ignore_errors=True)
    for rel in ARQS:
        os.makedirs(os.path.dirname(os.path.join(ENS, rel)), exist_ok=True); shutil.copyfile(os.path.join(SCRIPTS, rel), os.path.join(ENS, rel))


def csc(nome, fontes, refs, defs):
    os.makedirs(SECO, exist_ok=True); rsp = os.path.join(SECO, nome + ".rsp")
    with io.open(rsp, "w", encoding="utf-8") as w:
        w.write("-target:library\n-nologo\n-nostdlib+\n-langversion:9.0\n-nowarn:0169,USG0001,CS0618,CS0414,CS0649\n-warn:0\n")
        w.write('-out:"%s"\n-define:%s\n' % (os.path.join(SECO, nome + ".dll"), defs))
        for r in refs: w.write('-r:"%s"\n' % r)
        for s in fontes: w.write('"%s"\n' % s)
    r = subprocess.run(["dotnet", CSC, "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if re.search(r"error CS\d+", l)]
    for l in erros[:15]: L("      " + l[:260])
    if r.returncode != 0 and not erros: L("      " + (r.stdout + r.stderr)[:600])
    return r.returncode == 0 and not erros, len(erros)


def projeto(csproj):
    t = io.open(os.path.join(UNITY, csproj), encoding="utf-8").read()
    fontes = re.findall(r'<Compile Include="([^"]+)"', t)
    defs = re.search(r"<DefineConstants>([^<]+)</DefineConstants>", t).group(1)
    refs = [r if os.path.isabs(r) else os.path.join(UNITY, r) for r in re.findall(r"<HintPath>([^<]+)</HintPath>", t)]
    refs = [r for r in refs if os.path.exists(r)]
    for pr in re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', t):
        d = os.path.join(UNITY, "Library", "ScriptAssemblies", pr + ".dll")
        if os.path.exists(d): refs.append(d)
    return fontes, defs, refs


def jogo(nome):
    fontes, defs, refs = projeto("Assembly-CSharp.csproj")
    pre = "Assets\\PipaVerse\\Scripts\\"; lista = []
    for f in fontes:
        p = os.path.join(UNITY, f)
        if f.startswith(pre) and os.path.exists(os.path.join(ENS, f[len(pre):])): p = os.path.join(ENS, f[len(pre):])
        lista.append(p)
    tl = os.path.join(ENS, "Mundo", "TesteLeve.cs")
    if os.path.exists(tl) and (pre + "Mundo\\TesteLeve.cs") not in fontes: lista.append(tl)
    refs = [r for r in refs if not r.lower().endswith("assembly-csharp.dll")]
    ok, n = csc(nome, lista, refs, defs)
    return ok, n, len(lista)


def main():
    if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); return 4
    tudo = True
    L("P10 provar.py — %s — tudo em cópia (ensaio/Scripts); nada gravado no jogo; Unity não aberto por este script" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    m0 = {rel: md5(os.path.join(SCRIPTS, rel)) for rel in ARQS}
    for rel in ARQS: L("   disco %s md5 %s" % (rel.replace("\\", "/"), m0[rel]))
    copiar()
    r, o = py("--conferir", "--copia", ENS); L("1. --conferir (antes): código %d\n%s" % (r, o)); tudo &= r == 0 and "NÃO ACHADA" not in o
    ok0, n0, q0 = jogo("jogo_antes"); L("2. jogo SEM patch (referência): %s (%d fontes)" % ("0 erros" if ok0 else "%d erros" % n0, q0)); tudo &= ok0
    for partes in ("A", "B", "C", "A,B,C"):
        copiar()
        r, o = py("--aplicar", "--partes", partes, "--copia", ENS)
        ok, n, q = jogo("jogo_" + partes.replace(",", ""))
        r2, _ = py("--aplicar", "--partes", partes, "--copia", ENS)
        L("3. partes %-5s: --aplicar código %d; compilação do jogo %s (%d fontes); 2º --aplicar código %d (tem que recusar)" % (partes, r, "0 erros" if ok else "%d ERROS" % n, q, r2))
        tudo &= r == 0 and ok and r2 != 0
        if partes == "A,B,C":
            fe, de, re_ = projeto("Assembly-CSharp-Editor.csproj")
            re_ = [x for x in re_ if not x.lower().endswith("assembly-csharp.dll")] + [os.path.join(SECO, "jogo_ABC.dll")]
            for s in ("p10_mem.cs", "p10_leve.cs"):
                p = os.path.join(RAIZ, "tools", "ue", "rs", s)
                if not os.path.exists(p): L("4. %s: não existe" % s); tudo = False; continue
                ok, n = csc(s[:-3], [p], re_, de); L("4. %s contra o jogo com A,B,C: %s" % (s, "0 erros" if ok else "%d ERROS" % n)); tudo &= ok
        r, o = py("--desfazer", "--partes", partes, "--copia", ENS)
        iguais = all(md5(os.path.join(ENS, rel)) == m0[rel] for rel in ARQS); sem = not os.path.exists(os.path.join(ENS, "Mundo", "TesteLeve.cs"))
        L("5. partes %-5s: --desfazer código %d; md5 dos 2 arquivos %s; TesteLeve.cs %s" % (partes, r, "IGUAL ao disco" if iguais else "DIFERENTE", "apagado" if sem else "FICOU"))
        tudo &= r == 0 and iguais and sem
    L("RESULTADO: %s" % ("TUDO PASSOU" if tudo else "FALHOU — ver acima"))
    io.open(os.path.join(AQUI, "prova.txt"), "w", encoding="utf-8").write("\n".join(LOG) + "\n")
    return 0 if tudo else 1


if __name__ == "__main__":
    sys.exit(main())
