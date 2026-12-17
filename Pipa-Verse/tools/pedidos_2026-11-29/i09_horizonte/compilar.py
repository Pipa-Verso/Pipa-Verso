# -*- coding: utf-8 -*-
# i09 — prova fora do Unity, tudo em CÓPIA (pasta temporária nova): nada é gravado no projeto, a trava real não é tocada.
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py     (pegue antes tools/.trava_compilar)
# 0. gera i09_gerar_conferir.cs (cópia do i09_gerar.cs com MODO = "conferir")
# 1. aplicar.py: sem argumento/--help/erro/dois modos -> código 2; dono.txt de outro dono -> recusado
# 2. --conferir/--aplicar na cópia; 2º --aplicar recusado; --desfazer apaga tudo (também os assets gerados de mentira)
# 3. compila Assembly-CSharp com o HorizonteSilhuetas.cs novo (csc do editor 6000.3.25f1, lista do Unity em Library/Bee) -> 0 erros
# 4. compila Assembly-CSharp-Editor + i09_gerar.cs (o roteiro do rs.sh, classe Script) -> 0 erros
import os, sys, io, datetime, hashlib, shutil, subprocess, tempfile
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
P = os.path.join(RAIZ, "PipaVerse-Unity63"); SCR = os.path.join(P, r"Assets\PipaVerse\Scripts")
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag")
PARAR = os.path.join(RAIZ, r"tools\.PARAR_MEMORIA")
APL = os.path.join(AQUI, "aplicar.py"); GER = os.path.join(AQUI, "i09_gerar.cs"); GERC = os.path.join(AQUI, "i09_gerar_conferir.cs")
NOVO_CS = os.path.join(AQUI, r"novo\Scripts\Mundo\HorizonteSilhuetas.cs")
SAI = []; RUIM = [0]


def L(s=""): print(s); SAI.append(s)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def confere(ok, t): L(("  OK    " if ok else "  FALHA ") + t); RUIM[0] += 0 if ok else 1
def py(*a):
    r = subprocess.run([sys.executable, APL] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8")); return r.returncode, r.stdout + r.stderr


def csc(nome, linhas, c, vigiar):
    rsp = os.path.join(c, nome.split(" ")[0] + ".rsp"); io.open(rsp, "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    saida = (r.stdout + r.stderr).splitlines()
    erros = [l for l in saida if ": error " in l or l.startswith("error ")]
    avisos = [l for l in saida if any(v in l for v in vigiar) and ": warning " in l]
    L("  %s %s: %d erros (código de saída %d), avisos nos arquivos do i09: %d, às %s" % ("OK    " if not erros and r.returncode == 0 else "FALHA ", nome, len(erros), r.returncode, len(avisos), datetime.datetime.now().strftime("%H:%M:%S")))
    for l in (erros + avisos)[:15]: L("        " + l[:300])
    RUIM[0] += 1 if erros or r.returncode else 0


def lista(rsp_nome, c, saida_dll, extras):
    out = []
    for l in io.open(os.path.join(BEE, rsp_nome), encoding="utf-8-sig").read().splitlines():
        if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:"): continue
        if l.startswith("-out:"): l = '-out:"%s"' % os.path.join(c, saida_dll)
        out.append(l)
    for e in extras: out.append('"%s"' % e)
    return out


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if os.path.exists(PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
    L("i09 — compilação e prova (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    t = io.open(GER, encoding="utf-8").read()
    assert t.count('const string MODO = "aplicar";') == 1
    io.open(GERC, "w", encoding="utf-8", newline="\n").write(t.replace('const string MODO = "aplicar";', 'const string MODO = "conferir";'))
    confere('MODO = "conferir"' in io.open(GERC, encoding="utf-8").read(), "i09_gerar_conferir.cs gerado (MODO = conferir)")
    pv = os.path.join(P, r"Assets\PipaVerse")
    antes = {a: os.path.exists(os.path.join(pv, a)) for a in (r"Scripts\Mundo\HorizonteSilhuetas.cs", r"Shaders\HorizonteSilhueta.shader", r"Resources\Horizonte")}
    L("projeto antes: %s" % antes)
    L(""); L("1. aplicar.py sem modo válido")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = py(*a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso" % (" ".join(a_) or "(sem argumento)", r))
    c = tempfile.mkdtemp(prefix="i09_"); cpv = os.path.join(c, r"Assets\PipaVerse")
    for d in (r"Scripts\Mundo", "Shaders", "Resources"): os.makedirs(os.path.join(cpv, d))
    L(""); L("2. ida e volta na cópia %s" % c)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i07 — outra tarefa\n")
    r, o = py("--aplicar", "--copia", c); confere(r == 3 and not os.listdir(os.path.join(cpv, "Shaders")), "dono.txt de outra tarefa: --aplicar RECUSADO (código %d), nada gravado" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i09 horizonte\n")
    r1, o1 = py("--conferir", "--copia", c); confere(r1 == 0 and not os.listdir(os.path.join(cpv, "Shaders")), "--conferir (%d): %s" % (r1, o1.strip().splitlines()[-1][:160]))
    r2, o2 = py("--aplicar", "--copia", c); arq = os.path.join(cpv, r"Scripts\Mundo\HorizonteSilhuetas.cs")
    confere(r2 == 0 and os.path.exists(arq) and os.path.exists(os.path.join(cpv, r"Shaders\HorizonteSilhueta.shader.meta")), "--aplicar (%d) -> 4 arquivos na cópia" % r2)
    r3, _ = py("--aplicar", "--copia", c); confere(r3 == 3, "2º --aplicar RECUSADO (código %d)" % r3)
    if r2 == 0:
        jogo = lista("Assembly-CSharp.rsp", c, "Assembly-CSharp.dll", [arq])
        confere(sum(1 for l in jogo if "HorizonteSilhuetas.cs" in l) == 1, "a lista do Unity leva o HorizonteSilhuetas.cs da cópia (1 vez)")
        csc("Assembly-CSharp [i09 HorizonteSilhuetas]", jogo, c, ["HorizonteSilhuetas.cs"])
        ed = lista("Assembly-CSharp-Editor.rsp", c, "Assembly-CSharp-Editor.dll", [GER])
        csc("Assembly-CSharp-Editor [i09_gerar.cs]", ed, c, ["i09_gerar.cs"])
    # assets "gerados" de mentira para provar que o --desfazer leva também a pasta Resources/Horizonte
    g = os.path.join(cpv, r"Resources\Horizonte"); os.makedirs(g, exist_ok=True)
    for f in ("HorizonteSilhuetas.asset", "HorizonteSilhuetas.asset.meta", "HorizonteSilhueta.mat", "HorizonteSilhueta.mat.meta"): io.open(os.path.join(g, f), "w").write("x")
    io.open(g + ".meta", "w").write("x")
    r4, o4 = py("--desfazer", "--copia", c)
    sobra = [os.path.relpath(os.path.join(d, f), c) for d, _, fs in os.walk(cpv) for f in fs]
    confere(r4 == 0 and not sobra and not os.path.exists(g), "--desfazer (%d) -> cópia sem nenhum arquivo do i09 (sobra: %s)" % (r4, sobra))
    depois = {a: os.path.exists(os.path.join(pv, a)) for a in antes}
    confere(depois == antes, "projeto intacto: %s" % depois)
    shutil.rmtree(c, ignore_errors=True)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if RUIM[0] == 0 else "%d FALHA(S)" % RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
    sys.exit(1 if RUIM[0] else 0)


if __name__ == "__main__":
    main()
