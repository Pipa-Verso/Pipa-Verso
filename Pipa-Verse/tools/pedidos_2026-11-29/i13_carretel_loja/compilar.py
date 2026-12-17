# -*- coding: utf-8 -*-
# i13 — prova fora do Unity, tudo em CÓPIA (pasta temporária nova): nada é gravado no projeto, a trava real não é tocada.
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py     (pegue antes tools/.trava_compilar)
# 1. aplicar.py: sem argumento/--help/erro/dois modos -> código 2; dono.txt de outro dono -> recusado
# 2. --conferir/--aplicar na cópia; 2º --aplicar recusado; compila Assembly-CSharp com os 8 .cs novos + CoresCarretel.cs (csc do editor
#    6000.3.25f1, lista do Unity em Library/Bee) -> 0 erros; --desfazer devolve todos os md5 de partida e apaga os novos
# 3. md5 de partida "errado" num arquivo -> --aplicar recusa e NADA é gravado
import os, sys, io, datetime, hashlib, shutil, subprocess, tempfile
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
P = os.path.join(RAIZ, "PipaVerse-Unity63"); SCR = os.path.join(P, r"Assets\PipaVerse\Scripts")
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag")
PARAR = os.path.join(RAIZ, r"tools\.PARAR_MEMORIA")
APL = os.path.join(AQUI, "aplicar.py")
sys.path.insert(0, AQUI)
SAI = []; RUIM = [0]
S = "Assets/PipaVerse/Scripts/"
TROCA = ["Historia/Equipamento.cs", "Demo/EstadoDemo.cs", "Demo/Inventario.cs", "Demo/VitrinePrevia.cs", "JogoCenasLoja.cs",
         "CarretelNaMao.cs", "JogoEquipamento.cs", "JogoDemo.cs"]
NOVO = "Demo/CoresCarretel.cs"


def L(s=""): print(s); SAI.append(s)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def confere(ok, t): L(("  OK    " if ok else "  FALHA ") + t); RUIM[0] += 0 if ok else 1
def py(*a):
    r = subprocess.run([sys.executable, APL] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace"); return r.returncode, r.stdout + r.stderr


def csc(nome, linhas, c):
    rsp = os.path.join(c, nome.split()[0] + ".rsp"); io.open(rsp, "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
    nomes = [os.path.basename(f) for f in TROCA] + ["CoresCarretel.cs"]
    avisos = [l for l in (r.stdout + r.stderr).splitlines() if ": warning " in l and any(n in l for n in nomes) and "i13" in l]
    L("  %s %s: %d erros (código de saída %d), avisos nas linhas do i13: %d, às %s" % ("OK    " if not erros and r.returncode == 0 else "FALHA ", nome, len(erros), r.returncode, len(avisos), datetime.datetime.now().strftime("%H:%M:%S")))
    for l in (erros + avisos)[:20]: L("        " + l[:300])
    RUIM[0] += 1 if erros or r.returncode else 0


def copia_nova():
    c = tempfile.mkdtemp(prefix="i13_")
    for f in TROCA:
        d = os.path.join(c, (S + f).replace("/", os.sep)); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(os.path.join(SCR, f.replace("/", os.sep)), d)
    os.makedirs(os.path.join(c, (S + "Demo").replace("/", os.sep)), exist_ok=True)
    return c


def md5s(c): return {f: (md5(os.path.join(c, (S + f).replace("/", os.sep))) if os.path.exists(os.path.join(c, (S + f).replace("/", os.sep))) else None) for f in TROCA + [NOVO, NOVO + ".meta"]}


def main():
    if os.path.exists(PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
    L("i13 — compilação e prova (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    orig = {f: md5(os.path.join(SCR, f.replace("/", os.sep))) for f in TROCA}
    for f in TROCA: L("projeto: %-26s md5 %s" % (f, orig[f]))
    confere(not os.path.exists(os.path.join(SCR, NOVO.replace("/", os.sep))), "projeto ainda sem %s" % NOVO)
    L(""); L("1. aplicar.py sem modo válido")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = py(*a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    c = copia_nova(); m0 = md5s(c)
    L(""); L("2. ida e volta na cópia %s" % c)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i07 — outra tarefa\n")
    r, o = py("--aplicar", "--copia", c); confere(r == 3 and md5s(c) == m0, "dono.txt de outra tarefa: --aplicar RECUSADO (código %d), arquivos intactos" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i13 carretel loja\n")
    r1, o1 = py("--conferir", "--copia", c); confere(r1 == 0 and md5s(c) == m0, "--conferir (%d), nada gravado" % r1)
    for l in o1.strip().splitlines(): L("        " + l)
    r2, o2 = py("--aplicar", "--copia", c); m1 = md5s(c)
    confere(r2 == 0 and all(m1[f] != m0[f] for f in TROCA) and m1[NOVO] is not None, "--aplicar (%d): 8 trocados + CoresCarretel.cs criado" % r2)
    r3, _ = py("--aplicar", "--copia", c); confere(r3 == 3 and md5s(c) == m1, "2º --aplicar RECUSADO (código %d), arquivos intactos" % r3)
    if r2 == 0:
        troca = {S + f: os.path.join(c, (S + f).replace("/", os.sep)) for f in TROCA}
        jogo = []
        for l in io.open(os.path.join(BEE, "Assembly-CSharp.rsp"), encoding="utf-8-sig").read().splitlines():
            if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:"): continue
            if l.startswith("-out:"): l = '-out:"%s"' % os.path.join(c, "Assembly-CSharp.dll")
            k = l.strip('"').replace("\\", "/")
            if k in troca: l = '"%s"' % troca[k]
            jogo.append(l)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(SCR):      # .cs novo no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), P).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
        jogo.append('"%s"' % os.path.join(c, (S + NOVO).replace("/", os.sep)))
        usados = sum(1 for v in troca.values() if any(v in l for l in jogo))
        confere(usados == len(TROCA), "a lista do Unity usa os %d .cs da cópia + o CoresCarretel.cs novo" % usados)
        csc("Assembly-CSharp [i13 cores do carretel]", jogo, c)
    r4, o4 = py("--desfazer", "--copia", c); m4 = md5s(c)
    confere(r4 == 0 and m4 == m0, "--desfazer (%d): os 8 com o md5 de partida, CoresCarretel.cs(.meta) apagados" % r4)
    if r4 != 0: L("        " + o4[:600])
    shutil.rmtree(c, ignore_errors=True)
    L(""); L("3. md5 de partida diferente (outra tarefa mexeu) -> recusa sem gravar nada")
    c = copia_nova(); io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i13\n")
    alvo = os.path.join(c, (S + "CarretelNaMao.cs").replace("/", os.sep)); io.open(alvo, "ab").write(b"// outra tarefa\r\n")
    m5 = md5s(c); r5, o5 = py("--aplicar", "--copia", c)
    confere(r5 == 1 and md5s(c) == m5, "CarretelNaMao.cs mudado: --aplicar RECUSADO (código %d), nenhum arquivo gravado" % r5)
    shutil.rmtree(c, ignore_errors=True)
    confere(all(md5(os.path.join(SCR, f.replace("/", os.sep))) == orig[f] for f in TROCA) and not os.path.exists(os.path.join(SCR, NOVO.replace("/", os.sep))), "projeto intacto (8 md5 iguais, sem CoresCarretel.cs)")
    L(""); L("RESULTADO: %s" % ("TUDO OK" if RUIM[0] == 0 else "%d FALHA(S)" % RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
    sys.exit(1 if RUIM[0] else 0)


if __name__ == "__main__":
    main()
