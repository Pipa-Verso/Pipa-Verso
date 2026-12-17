# -*- coding: utf-8 -*-
# i03 — prova fora do Unity, tudo em CÓPIA (pasta temporária nova): nada é gravado no projeto, a trava real não é tocada.
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py     (pegue antes tools/.trava_compilar)
# 1. aplicar.py: sem argumento/--help/erro/dois modos -> código 2; dono.txt de outro dono -> recusado
# 2. --conferir/--aplicar na cópia; 2º --aplicar recusado; compila Assembly-CSharp com o MetrosPipa.cs novo (csc do editor 6000.3.25f1,
#    lista do Unity em Library/Bee) -> 0 erros; --desfazer devolve o md5 de partida
import os, sys, io, datetime, hashlib, shutil, subprocess, tempfile
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
P = os.path.join(RAIZ, "PipaVerse-Unity63"); SCR = os.path.join(P, r"Assets\PipaVerse\Scripts")
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag")
PARAR = os.path.join(RAIZ, r"tools\.PARAR_MEMORIA")
ORIG = os.path.join(SCR, r"UI\MetrosPipa.cs"); APL = os.path.join(AQUI, "aplicar.py")
SAI = []; RUIM = [0]


def L(s=""): print(s); SAI.append(s)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def confere(ok, t): L(("  OK    " if ok else "  FALHA ") + t); RUIM[0] += 0 if ok else 1
def py(*a):
    r = subprocess.run([sys.executable, APL] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace"); return r.returncode, r.stdout + r.stderr


def csc(nome, linhas, c):
    rsp = os.path.join(c, nome + ".rsp"); io.open(rsp, "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
    avisos = [l for l in (r.stdout + r.stderr).splitlines() if "MetrosPipa.cs" in l and ": warning " in l]
    L("  %s %s: %d erros (código de saída %d), avisos no MetrosPipa.cs: %d, às %s" % ("OK    " if not erros and r.returncode == 0 else "FALHA ", nome, len(erros), r.returncode, len(avisos), datetime.datetime.now().strftime("%H:%M:%S")))
    for l in (erros + avisos)[:15]: L("        " + l[:300])
    RUIM[0] += 1 if erros or r.returncode else 0


def main():
    if os.path.exists(PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
    L("i03 — compilação e prova (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    m0 = md5(ORIG); L("projeto: MetrosPipa.cs md5 %s" % m0)
    L(""); L("1. aplicar.py sem modo válido")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = py(*a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    c = tempfile.mkdtemp(prefix="i03_"); arq = os.path.join(c, "MetrosPipa.cs"); shutil.copy2(ORIG, arq)
    L(""); L("2. ida e volta na cópia %s" % c)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i07 — outra tarefa\n")
    r, o = py("--aplicar", "--copia", c); confere(r == 3 and md5(arq) == m0, "dono.txt de outra tarefa: --aplicar RECUSADO (código %d), arquivo intacto" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i03 etiquetas\n")
    r1, o1 = py("--conferir", "--copia", c); confere(r1 == 0 and md5(arq) == m0, "--conferir (%d): %s" % (r1, o1.strip()[:200]))
    r2, o2 = py("--aplicar", "--copia", c); m1 = md5(arq); confere(r2 == 0 and m1 != m0, "--aplicar (%d) -> md5 %s" % (r2, m1))
    r3, _ = py("--aplicar", "--copia", c); confere(r3 == 3 and md5(arq) == m1, "2º --aplicar RECUSADO (código %d), arquivo intacto" % r3)
    if r2 == 0:
        troca = {"Assets/PipaVerse/Scripts/UI/MetrosPipa.cs": arq}
        jogo = []
        for l in io.open(os.path.join(BEE, "Assembly-CSharp.rsp"), encoding="utf-8-sig").read().splitlines():
            if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:"): continue
            if l.startswith("-out:"): l = '-out:"%s"' % os.path.join(c, "Assembly-CSharp.dll")
            k = l.strip('"').replace("\\", "/")
            if k in troca: l = '"%s"' % troca[k]
            jogo.append(l)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(SCR):      # .cs novo no disco que a lista do Unity ainda não tem
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), P).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
        confere(any(arq in l for l in jogo), "a lista do Unity usa o MetrosPipa.cs da cópia")
        csc("Assembly-CSharp [i03 MetrosPipa]", jogo, c)
    r4, o4 = py("--desfazer", "--copia", c); confere(r4 == 0 and md5(arq) == m0, "--desfazer (%d) -> md5 %s = o do projeto" % (r4, md5(arq)))
    confere(md5(ORIG) == m0, "projeto intacto: MetrosPipa.cs md5 %s" % md5(ORIG))
    shutil.rmtree(c, ignore_errors=True)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if RUIM[0] == 0 else "%d FALHA(S)" % RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
    sys.exit(1 if RUIM[0] else 0)


if __name__ == "__main__":
    main()
