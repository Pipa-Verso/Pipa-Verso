# -*- coding: utf-8 -*-
# i01_i02 — prova fora do Unity, tudo em CÓPIA (pasta temporária nova): nada é gravado no projeto, a trava real não é tocada.
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py     (pegue antes tools/.trava_compilar)
# 1. aplicar.py: sem argumento/--help/erro/dois modos -> código 2; dono.txt de outro dono -> recusado
# 2. --conferir/--aplicar na cópia; 2º --aplicar recusado; compila Assembly-CSharp com os 7 .cs novos (csc do editor 6000.3.25f1,
#    lista do Unity em Library/Bee) -> 0 erros; --desfazer devolve o md5 de partida
import os, sys, io, datetime, hashlib, shutil, subprocess, tempfile
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
P = os.path.join(RAIZ, "PipaVerse-Unity63"); SCR = os.path.join(P, r"Assets\PipaVerse\Scripts")
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag")
PARAR = os.path.join(RAIZ, r"tools\.PARAR_MEMORIA")
RELS = [r"CameraRig.cs", r"MaosPipaPrimeiraPessoa.cs", r"AjustesPipaJogador.cs", r"JogoPipaJogabilidade.cs", r"Pipa.cs", r"Demo\Missao.cs", r"Mundo\StreamingSetores.cs"]
APL = os.path.join(AQUI, "aplicar.py")
SAI = []; RUIM = [0]


def L(s=""): print(s); SAI.append(s)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def confere(ok, t): L(("  OK    " if ok else "  FALHA ") + t); RUIM[0] += 0 if ok else 1
def py(*a):
    r = subprocess.run([sys.executable, APL] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace"); return r.returncode, r.stdout + r.stderr


def csc(nome, linhas, c):
    rsp = os.path.join(c, nome.split()[0] + ".rsp"); io.open(rsp, "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
    meus = [os.path.basename(x).lower() for x in RELS]
    avisos = [l for l in (r.stdout + r.stderr).splitlines() if ": warning " in l and any(m in l.lower() for m in meus) and "antes_i01" not in l]
    L("  %s %s: %d erros (código de saída %d), avisos nos 7 arquivos: %d, às %s" % ("OK    " if not erros and r.returncode == 0 else "FALHA ", nome, len(erros), r.returncode, len(avisos), datetime.datetime.now().strftime("%H:%M:%S")))
    for l in (erros + avisos)[:25]: L("        " + l[:300])
    RUIM[0] += 1 if erros or r.returncode else 0


def main():
    if os.path.exists(PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
    L("i01_i02 — compilação e prova (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    m0 = {rel: md5(os.path.join(SCR, rel)) for rel in RELS}
    for rel in RELS: L("projeto: %-28s md5 %s" % (rel, m0[rel]))
    L(""); L("1. aplicar.py sem modo válido")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = py(*a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    c = tempfile.mkdtemp(prefix="i01_")
    for rel in RELS:
        os.makedirs(os.path.dirname(os.path.join(c, rel)), exist_ok=True); shutil.copy2(os.path.join(SCR, rel), os.path.join(c, rel))
    def todos(): return {rel: md5(os.path.join(c, rel)) for rel in RELS}
    L(""); L("2. ida e volta na cópia %s" % c)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i07 — outra tarefa\n")
    r, o = py("--aplicar", "--copia", c); confere(r == 3 and todos() == m0, "dono.txt de outra tarefa: --aplicar RECUSADO (código %d), arquivos intactos" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i01_i02 camera pipa\n")
    r1, o1 = py("--conferir", "--copia", c); confere(r1 == 0 and todos() == m0, "--conferir (%d):\n%s" % (r1, o1.rstrip()))
    r2, o2 = py("--aplicar", "--copia", c); m1 = todos(); confere(r2 == 0 and all(m1[k] != m0[k] for k in RELS), "--aplicar (%d):\n%s" % (r2, o2.rstrip()))
    r3, _ = py("--aplicar", "--copia", c); confere(r3 == 3 and todos() == m1, "2º --aplicar RECUSADO (código %d), arquivos intactos" % r3)
    if r2 == 0:
        troca = {"Assets/PipaVerse/Scripts/" + rel.replace("\\", "/"): os.path.join(c, rel) for rel in RELS}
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
        confere(sum(1 for v in troca.values() if any(v in l for l in jogo)) == len(RELS), "a lista do Unity usa os 7 .cs da cópia")
        csc("Assembly-CSharp [i01_i02]", jogo, c)
    r4, o4 = py("--desfazer", "--copia", c); confere(r4 == 0 and todos() == m0, "--desfazer (%d) -> os 7 md5 = os do projeto" % r4)
    confere({rel: md5(os.path.join(SCR, rel)) for rel in RELS} == m0, "projeto intacto (7 arquivos com o md5 de partida)")
    shutil.rmtree(c, ignore_errors=True)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if RUIM[0] == 0 else "%d FALHA(S)" % RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
    sys.exit(1 if RUIM[0] else 0)


if __name__ == "__main__":
    main()
