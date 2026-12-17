# -*- coding: utf-8 -*-
# i05b — compilação a seco fora do Unity, em CÓPIA (pasta temporária), com o csc do editor 6000.3.25f1 (funções do t26 b19/provar.py).
#   [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
# Prova: aplicar.py sem modo -> 2; dono.txt de outro -> recusado; --conferir/--aplicar na cópia; 2º --aplicar recusado;
# Assembly-CSharp com PovoarCidade.cs e TrafegoCidade.cs novos (0 erros); os 3 scripts de editor (i05_apagar_cena*.cs,
# i05_desfazer_cena.cs) contra o Assembly-CSharp novo + UnityEditor (0 erros); --desfazer devolve o md5 de partida.
import os, sys, io, shutil, tempfile, subprocess, datetime, hashlib
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = r"D:\Pipa Verse\Pipa-Verse"
sys.path.insert(0, os.path.join(RAIZ, r"tools\pedidos_2026-11-22\t26_pipa_parede\b19"))
import provar as P
try: sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception: pass
APL = os.path.join(AQUI, "aplicar.py")
MEUS = {"Assets/PipaVerse/Scripts/Mundo/PovoarCidade.cs": r"Mundo\PovoarCidade.cs", "Assets/PipaVerse/Scripts/Trafego/TrafegoCidade.cs": r"Trafego\TrafegoCidade.cs"}
EDITOR = ["i05_apagar_cena.cs", "i05_apagar_cena_aplicar.cs", "i05_desfazer_cena.cs"]
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def py(script, *a):
    r = subprocess.run([sys.executable, script] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace"); return r.returncode, r.stdout + r.stderr

def main():
    L = P.L; ok = P.confere
    L("i05b — compilação a seco (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    c = tempfile.mkdtemp(prefix="i05b_")
    for rel, r in MEUS.items():
        p = os.path.join(P.SCR, r); shutil.copy2(p, os.path.join(c, os.path.basename(p))); L("projeto: %s md5 %s" % (rel, md5(p)))
    ini = {n: md5(os.path.join(c, n)) for n in os.listdir(c) if n.endswith(".cs")}
    for a in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = py(APL, *a); ok(r == 2, "aplicar.py %s -> código %d (só mostra o uso)" % (" ".join(a) or "(sem argumento)", r))
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i07 outra sessão\n")
    r, _ = py(APL, "--aplicar", "--copia", c)
    ok(r == 3 and all(md5(os.path.join(c, n)) == ini[n] for n in ini), "dono.txt de outro dono: --aplicar RECUSADO (%d), intacto" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i05\n")
    r1, o1 = py(APL, "--conferir", "--copia", c); r2, o2 = py(APL, "--aplicar", "--copia", c)
    ok(r1 == 0 and r2 == 0, "--conferir %d, --aplicar %d na cópia %s" % (r1, r2, c)); L(o1.strip()); L(o2.strip())
    r3, _ = py(APL, "--aplicar", "--copia", c); ok(r3 == 3, "2º --aplicar RECUSADO (%d)" % r3)
    troca = {rel: os.path.basename(r) for rel, r in MEUS.items()}
    jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
    tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
    for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem
        if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
        for f_ in fs_:
            rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
            if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
    L("  Assembly-CSharp: %d arquivos .cs (PovoarCidade.cs e TrafegoCidade.cs da cópia com o i05b)" % sum(1 for l in jogo if l.endswith('.cs"')))
    if P.csc("Assembly-CSharp [i05b]", jogo, c) == 0:
        ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
        ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
        ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
        for k, e in enumerate(EDITOR):
            P.csc("script de editor %s" % e, ed + ['-out:"%s"' % os.path.join(c, "ed_%d.dll" % k), '"%s"' % os.path.join(AQUI, e)], c)
    d, od = py(APL, "--desfazer", "--copia", c)
    ok(d == 0 and all(md5(os.path.join(c, n)) == ini[n] for n in ini), "--desfazer (%d): os 2 arquivos voltam ao md5 de partida %s" % (d, sorted(ini.values())))
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    shutil.rmtree(c, ignore_errors=True)
    sys.exit(1 if P.RUIM[0] else 0)

if __name__ == "__main__":
    main()
