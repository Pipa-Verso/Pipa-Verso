# -*- coding: utf-8 -*-
# i06 — compilação a seco FORA do Unity, numa cópia (pasta temporária): copia só os arquivos que o aplicar.py toca, aplica lá
# (--aplicar --copia), compila Assembly-CSharp (csc do editor 6000.3.25f1, lista do Unity em Library/Bee) com os arquivos trocados,
# compila Assembly-CSharp-Editor (com o QualidadeVisual.cs trocado) contra ele, desfaz na cópia e confere o md5. Grava compilacao.txt.
# Uso (trava de compilação do lote):  [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, io, shutil, tempfile, datetime, hashlib, subprocess
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
B19 = os.path.join(AQUI, "..", "..", "pedidos_2026-11-22", "t26_pipa_parede", "b19"); sys.path.insert(0, os.path.abspath(B19))
import provar as P   # csc(), base(), L, SAI, RUIM — o main() dele não roda no import
import trocas as TR
UN = P.P
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)


def py(*a):
    r = subprocess.run([sys.executable, os.path.join(AQUI, "aplicar.py")] + list(a), capture_output=True, text=True, encoding="utf-8",
                       errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    return r.returncode, (r.stdout + r.stderr).strip()


def main():
    P.L("i06 compilação a seco (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    c = tempfile.mkdtemp(prefix="i06_")
    rels = sorted({r for r, _, _, _ in TR.TROCAS}); ini = {}
    for r in rels:
        d = os.path.join(c, r); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copyfile(os.path.join(UN, r), d); ini[r] = md5(d)
    r0, o0 = py("--conferir", "--copia", c); P.confere(r0 == 0, "--conferir na cópia: código %d" % r0)
    r1, o1 = py("--aplicar", "--copia", c); P.confere(r1 == 0, "--aplicar na cópia %s: código %d" % (c, r1))
    P.L(o1[-2500:])
    r2, _ = py("--aplicar", "--copia", c); P.confere(r2 == 3, "2º --aplicar na cópia recusado (código %d)" % r2)
    r3, _ = py(); P.confere(r3 == 2, "sem argumento: só mostra o uso (código %d)" % r3)
    if r1 == 0:
        cs = {r: os.path.join(c, r) for r in rels if r.endswith(".cs")}
        jogo = []
        for l in P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, {}):
            k = l.strip('"').replace("\\", "/")
            if k in cs: l = '"%s"' % cs[k]
            jogo.append(l)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):      # .cs no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), UN).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in cs: jogo.append('"%s"' % rel)
        usados = [r for r in cs if any(l.strip('"').replace("\\", "/") == cs[r].replace("\\", "/") for l in jogo)]
        P.L("  Assembly-CSharp: %d arquivos .cs (trocados: %s)" % (sum(1 for l in jogo if l.endswith('.cs"')), ", ".join(os.path.basename(u) for u in usados)))
        if P.csc("Assembly-CSharp [i06]", jogo, c) == 0:
            ed = []
            for l in P.base("Assembly-CSharp-Editor.rsp", "ed.dll", c, {}):
                if "Assembly-CSharp.ref.dll" in l or (l.startswith("-r:") and l.rstrip('"').endswith("Assembly-CSharp.dll")): continue
                k = l.strip('"').replace("\\", "/")
                if k in cs: l = '"%s"' % cs[k]
                ed.append(l)
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            qv = any(os.path.basename(l.strip('"')) == "QualidadeVisual.cs" and c.replace("\\", "/") in l.replace("\\", "/") for l in ed)
            P.confere(qv, "QualidadeVisual.cs trocado entrou no Assembly-CSharp-Editor")
            P.csc("Assembly-CSharp-Editor [contra o Assembly-CSharp i06]", ed, c)
    d, od = py("--desfazer", "--copia", c); P.confere(d == 0, "--desfazer na cópia: código %d" % d)
    volta = all(md5(os.path.join(c, r)) == ini[r] for r in rels)
    P.confere(volta, "depois do desfazer: %d arquivos com o md5 de antes" % len(rels))
    P.L(""); P.L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    shutil.rmtree(c, ignore_errors=True)
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
